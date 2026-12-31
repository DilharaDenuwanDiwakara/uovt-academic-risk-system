using System.Text.Json;
using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Predictions;

public record PredictionSummary(
    Guid Id, string StudentKey, string BatchCode, string ModuleCode, string ModuleTitle, int Semester,
    PredictionStatus Status, double? Probability, RiskLevel? RiskLevel, IReadOnlyList<string> Reasons, string ModelVersion);

public record PastResult(string ModuleCode, string ModuleTitle, int Semester, string? Grade, ResultStatus Outcome, int Attempt);

public record PredictionDetail(PredictionSummary Summary, JsonElement Features, IReadOnlyList<PastResult> History);

public record RunSummary(
    Guid Id, string BatchCode, string ModuleCode, string ModuleTitle, int Semester, string ModelVersion, DateTime CreatedAt,
    int High, int Medium, int Low, int InsufficientEvidence);

/// <summary>Objective 1: collects earlier results, asks the ML service for risks and stores them.</summary>
public class PredictionService(IAppDbContext db, IMlServiceClient ml, ICurrentUser user)
{
    private const int BatchSize = 500;

    public async Task<RunSummary> RunAsync(Guid academicBatchId, string moduleCode, CancellationToken ct)
    {
        var batch = await db.AcademicBatches.AsNoTracking().FirstOrDefaultAsync(b => b.Id == academicBatchId, ct)
            ?? throw new NotFoundException("Batch not found.");
        var module = await db.CurriculumModules.AsNoTracking().Include(m => m.Module)
            .FirstOrDefaultAsync(m => m.CurriculumId == batch.CurriculumId && m.Module.Code == moduleCode, ct)
            ?? throw new NotFoundException($"Module {moduleCode} is not in this batch's curriculum.");

        // Everyone takes a compulsory module. For electives, use the registered students when they are known.
        var students = await db.Students.AsNoTracking()
            .Where(s => s.AcademicBatchId == batch.Id
                && (module.ModuleType == ModuleType.Compulsory
                    || s.Enrollments.Any(e => e.CurriculumModuleId == module.Id)
                    || !db.StudentModuleEnrollments.Any(e => e.CurriculumModuleId == module.Id && e.Student.AcademicBatchId == batch.Id)))
            .OrderBy(s => s.StudentKey).Select(s => new { s.Id, s.StudentKey }).ToListAsync(ct);
        if (students.Count == 0) throw new InvalidRequestException("This batch has no students.");

        var gradePoints = await db.GradeDefinitions.Where(g => g.CurriculumId == batch.CurriculumId)
            .ToDictionaryAsync(g => g.GradeCode, g => g.GradePoint, ct);
        var results = await EarlierResults(batch.IntakeYear, module.SemesterNumber)
            .Where(r => r.StudentModuleEnrollment.Student.AcademicBatchId == batch.Id)
            .Select(r => new
            {
                r.StudentModuleEnrollment.StudentId, r.StudentModuleEnrollment.CurriculumModule.Module.Code,
                r.StudentModuleEnrollment.CurriculumModule.Credits, r.StudentModuleEnrollment.CurriculumModule.GpaClassification,
                r.ExaminationPeriod.AcademicBatch.IntakeYear, r.ExaminationPeriod.SemesterNumber, r.GradeCode, r.Status, r.AttemptNumber,
            }).ToListAsync(ct);
        var history = results.ToLookup(r => r.StudentId, r => new MlHistoryItem(
            r.Code, Period.For(r.IntakeYear, r.SemesterNumber), r.Credits, r.GpaClassification == GpaClassification.Gpa,
            r.GradeCode is null ? null : gradePoints.GetValueOrDefault(r.GradeCode), r.Status, r.AttemptNumber));
        var related = await db.ModuleRelationships
            .Where(r => r.ModuleId == module.ModuleId && r.ApprovedBy != null && r.ApprovedBy != "")
            .Select(r => r.RelatedModule.Code).Distinct().ToListAsync(ct);
        var target = new MlTarget(
            moduleCode, module.SemesterNumber, module.Credits, Period.For(batch.IntakeYear, module.SemesterNumber), related);

        PredictionRun? run = null;
        foreach (var part in students.Chunk(BatchSize))
        {
            var items = part.Select(s => new MlPredictionItem(s.StudentKey, target, [.. history[s.Id]])).ToList();
            var response = await ml.PredictAsync(new MlPredictionRequest(items), ct);
            run ??= new PredictionRun
            {
                AcademicBatchId = batch.Id, CurriculumModuleId = module.Id, ModelVersion = response.ModelVersion,
                FeatureVersion = response.FeatureVersion, CreatedBy = user.UserName, CreatedAt = DateTime.UtcNow,
            };
            if (run.ModelVersion != response.ModelVersion)
                throw new ConflictException("The model changed during this run. Please run it again.");

            var byKey = response.Results.ToDictionary(r => r.StudentKey);
            foreach (var student in part)
            {
                if (!byKey.TryGetValue(student.StudentKey, out var result))
                    throw new MlServiceException("The ML service did not return a result for every student.");
                run.Predictions.Add(new RiskPrediction
                {
                    StudentId = student.Id, Status = result.Status, Probability = result.Probability,
                    RiskLevel = result.RiskLevel, Reasons = result.Reasons,
                    FeaturesJson = JsonSerializer.Serialize(result.Features),
                });
            }
        }

        db.PredictionRuns.Add(run!);
        db.Audit(user, "Predict", nameof(PredictionRun), run!.Id, $"{moduleCode}, batch {batch.BatchCode}, {students.Count} students, {run.ModelVersion}");
        await db.SaveChangesAsync(ct);
        return await RunSummaries(db.PredictionRuns.Where(r => r.Id == run.Id)).SingleAsync(ct);
    }

    /// <summary>All runs, newest first.</summary>
    public Task<List<RunSummary>> GetRunsAsync(CancellationToken ct) => RunSummaries(db.PredictionRuns).ToListAsync(ct);

    public async Task<List<PredictionSummary>> GetRunPredictionsAsync(Guid runId, CancellationToken ct)
    {
        if (!await db.PredictionRuns.AnyAsync(r => r.Id == runId, ct)) throw new NotFoundException("Prediction run not found.");
        return await Summaries(db.RiskPredictions.Where(p => p.PredictionRunId == runId)
            .OrderByDescending(p => p.Probability.HasValue).ThenByDescending(p => p.Probability).ThenBy(p => p.Student.StudentKey))
            .ToListAsync(ct);
    }

    public async Task<PredictionDetail> GetAsync(Guid id, CancellationToken ct)
    {
        var prediction = await db.RiskPredictions.AsNoTracking().Where(p => p.Id == id)
            .Select(p => new { p.StudentId, p.FeaturesJson, p.PredictionRun.AcademicBatch.IntakeYear })
            .FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Prediction not found.");
        var summary = await Summaries(db.RiskPredictions.Where(p => p.Id == id)).SingleAsync(ct);
        var history = await EarlierResults(prediction.IntakeYear, summary.Semester)
            .Where(r => r.StudentModuleEnrollment.StudentId == prediction.StudentId)
            .OrderBy(r => r.ExaminationPeriod.SemesterNumber).ThenBy(r => r.StudentModuleEnrollment.CurriculumModule.Module.Code)
            .Select(r => new PastResult(
                r.StudentModuleEnrollment.CurriculumModule.Module.Code, r.StudentModuleEnrollment.CurriculumModule.Module.Title,
                r.ExaminationPeriod.SemesterNumber, r.GradeCode, r.Status, r.AttemptNumber))
            .ToListAsync(ct);
        return new PredictionDetail(summary, JsonSerializer.Deserialize<JsonElement>(prediction.FeaturesJson), history);
    }

    /// <summary>Only results from before the target semester. This is what stops future grades from leaking into a prediction.</summary>
    private IQueryable<StudentModuleResult> EarlierResults(int intakeYear, int targetSemester)
    {
        var target = intakeYear * 2 + targetSemester;
        return db.StudentModuleResults.AsNoTracking().Where(r => r.Status != ResultStatus.Pending
            && r.ExaminationPeriod.AcademicBatch.IntakeYear * 2 + r.ExaminationPeriod.SemesterNumber < target);
    }

    private static IQueryable<RunSummary> RunSummaries(IQueryable<PredictionRun> query) =>
        query.OrderByDescending(r => r.CreatedAt).Select(r => new RunSummary(
            r.Id, r.AcademicBatch.BatchCode, r.CurriculumModule.Module.Code, r.CurriculumModule.Module.Title,
            r.CurriculumModule.SemesterNumber, r.ModelVersion, r.CreatedAt,
            r.Predictions.Count(p => p.RiskLevel == RiskLevel.High),
            r.Predictions.Count(p => p.RiskLevel == RiskLevel.Medium),
            r.Predictions.Count(p => p.RiskLevel == RiskLevel.Low),
            r.Predictions.Count(p => p.Status == PredictionStatus.InsufficientEvidence)));

    private static IQueryable<PredictionSummary> Summaries(IQueryable<RiskPrediction> query) =>
        query.Select(p => new PredictionSummary(
            p.Id, p.Student.StudentKey, p.PredictionRun.AcademicBatch.BatchCode, p.PredictionRun.CurriculumModule.Module.Code,
            p.PredictionRun.CurriculumModule.Module.Title, p.PredictionRun.CurriculumModule.SemesterNumber,
            p.Status, p.Probability, p.RiskLevel, p.Reasons, p.PredictionRun.ModelVersion));
}
