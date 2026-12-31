using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Data;

public record ResultRow(
    int Line, string StudentKey, string BatchCode, string IntakeYear, string Period, string ModuleCode, string Grade, string Attempt);

public record ImportError(int Line, string Message);

public record ImportReport(int RowsRead, int RowsAdded, int RowsAlreadyStored, IReadOnlyList<ImportError> Errors);

/// <summary>Reads the file format described in docs/DATA_FORMAT.md.</summary>
public interface IResultFileReader
{
    IReadOnlyList<ResultRow> Read(Stream file);
}

/// <summary>
/// Imports exam results, creating the batches, periods, students and enrolments they need.
/// If any row has an error, nothing is saved.
/// </summary>
public class ResultImportService(IAppDbContext db, IResultFileReader reader, ICurrentUser user)
{
    public async Task<ImportReport> ImportAsync(Stream file, CancellationToken ct)
    {
        var rows = reader.Read(file);
        var curricula = await db.Curricula.OrderByDescending(c => c.Version).Take(2).ToListAsync(ct);
        if (curricula.Count != 1)
            throw new InvalidRequestException(curricula.Count == 0
                ? "No curriculum is stored yet. Turn on SeedData:Uovt2022Curriculum and restart the API."
                : "The import supports one curriculum only. Extend it to choose a curriculum for each batch.");
        var curriculum = curricula[0];

        var modules = await db.CurriculumModules.Include(m => m.Module).Where(m => m.CurriculumId == curriculum.Id)
            .ToDictionaryAsync(m => m.Module.Code, ct);
        var grades = await db.GradeDefinitions.Where(g => g.CurriculumId == curriculum.Id).ToDictionaryAsync(g => g.GradeCode, ct);
        var batches = await db.AcademicBatches.Where(b => b.CurriculumId == curriculum.Id)
            .ToDictionaryAsync(b => (b.BatchCode, b.IntakeYear), ct);
        var periods = await db.AcademicPeriods.ToDictionaryAsync(p => (p.AcademicBatchId, p.SemesterNumber), ct);

        var keys = rows.Select(r => r.StudentKey).Distinct().ToList();
        var students = await db.Students.Where(s => keys.Contains(s.StudentKey)).ToDictionaryAsync(s => s.StudentKey, ct);
        // One student normally has one enrolment for each module. If there are more, the first one holds the attempts.
        var enrollments = (await db.StudentModuleEnrollments.Where(e => keys.Contains(e.Student.StudentKey))
                .OrderBy(e => e.AcademicPeriod.SemesterNumber).ToListAsync(ct))
            .GroupBy(e => (e.StudentId, e.CurriculumModuleId)).ToDictionary(g => g.Key, g => g.First());
        var stored = (await db.StudentModuleResults
                .Where(r => keys.Contains(r.StudentModuleEnrollment.Student.StudentKey))
                .Select(r => new
                {
                    r.StudentModuleEnrollment.Student.StudentKey, ModuleCode = r.StudentModuleEnrollment.CurriculumModule.Module.Code,
                    r.AttemptNumber, r.GradeCode, r.ExaminationPeriod.SemesterNumber,
                }).ToListAsync(ct))
            .GroupBy(r => (r.StudentKey, r.ModuleCode, r.AttemptNumber))
            .ToDictionary(g => g.Key, g => (g.First().GradeCode, g.First().SemesterNumber));

        var errors = new List<ImportError>();
        var seen = new HashSet<(string, string, int)>();
        var added = 0;
        var alreadyStored = 0;

        foreach (var row in rows)
        {
            void Error(string message) => errors.Add(new ImportError(row.Line, message));

            var before = errors.Count;
            if (row.StudentKey == "") Error("student_key is empty.");
            if (row.BatchCode == "") Error("batch_code is empty.");
            if (!int.TryParse(row.IntakeYear, out var intakeYear) || intakeYear is < 2000 or > 2100) Error($"intake_year '{row.IntakeYear}' must be a year, for example 2023.");
            if (!Period.IsValid(row.Period)) Error($"period '{row.Period}' must look like 2025-1 or 2025-2.");
            if (!modules.TryGetValue(row.ModuleCode, out var module)) Error($"module_code '{row.ModuleCode}' is not in the {curriculum.Version} curriculum.");
            if (!grades.TryGetValue(row.Grade, out var grade)) Error($"grade '{row.Grade}' is not a known grade code.");
            if (!int.TryParse(row.Attempt, out var attempt) || attempt < 1) Error($"attempt '{row.Attempt}' must be 1 or more.");
            if (errors.Count > before) continue;

            var examSemester = Period.SemesterIn(intakeYear, row.Period);
            if (examSemester < module!.SemesterNumber || examSemester > Period.LastSemester)
            {
                Error($"period {row.Period} is semester {examSemester} for intake {intakeYear}, but {row.ModuleCode} belongs to semester {module.SemesterNumber} and the last semester is {Period.LastSemester}.");
                continue;
            }
            var key = (row.StudentKey, row.ModuleCode, attempt);
            if (!seen.Add(key))
            {
                Error("The same student, module and attempt is in the file twice.");
                continue;
            }
            if (stored.TryGetValue(key, out var existing))
            {
                if (existing == (row.Grade, examSemester)) alreadyStored++;
                else Error($"Already stored with grade {existing.GradeCode} in semester {existing.SemesterNumber}. Stored results are not overwritten.");
                continue;
            }

            if (!batches.TryGetValue((row.BatchCode, intakeYear), out var batch))
            {
                batches[(row.BatchCode, intakeYear)] = batch = new AcademicBatch
                {
                    CurriculumId = curriculum.Id, BatchCode = row.BatchCode, IntakeYear = intakeYear,
                };
                db.AcademicBatches.Add(batch);
            }
            if (!students.TryGetValue(row.StudentKey, out var student))
            {
                students[row.StudentKey] = student = new Student { StudentKey = row.StudentKey, AcademicBatchId = batch.Id };
                db.Students.Add(student);
            }
            else if (student.AcademicBatchId != batch.Id)
            {
                Error($"This student already belongs to another batch than {row.BatchCode} ({intakeYear}).");
                continue;
            }

            Guid PeriodId(int semester)
            {
                if (!periods.TryGetValue((batch.Id, semester), out var period))
                {
                    periods[(batch.Id, semester)] = period = new AcademicPeriod
                    {
                        AcademicBatchId = batch.Id, SemesterNumber = semester, Label = Period.For(intakeYear, semester),
                    };
                    db.AcademicPeriods.Add(period);
                }
                return period.Id;
            }

            if (!enrollments.TryGetValue((student.Id, module.Id), out var enrollment))
            {
                enrollments[(student.Id, module.Id)] = enrollment = new StudentModuleEnrollment
                {
                    StudentId = student.Id, CurriculumModuleId = module.Id, AcademicPeriodId = PeriodId(module.SemesterNumber),
                };
                db.StudentModuleEnrollments.Add(enrollment);
            }
            db.StudentModuleResults.Add(new StudentModuleResult
            {
                StudentModuleEnrollmentId = enrollment.Id, ExaminationPeriodId = PeriodId(examSemester), AttemptNumber = attempt,
                GradeCode = row.Grade, Status = StatusFor(grade!),
            });
            added++;
        }

        // Nothing has been written yet, so returning here leaves the database as it was.
        if (errors.Count > 0) return new ImportReport(rows.Count, 0, alreadyStored, errors);

        db.Audit(user, "Import", nameof(StudentModuleResult), null, $"{added} added, {alreadyStored} already stored");
        await db.SaveChangesAsync(ct);
        return new ImportReport(rows.Count, added, alreadyStored, []);
    }

    /// <summary>Follows EarnsCredits in the grade definitions. The same rule is in datasets/reference/grades.csv.</summary>
    public static ResultStatus StatusFor(GradeDefinition grade) => grade switch
    {
        { EarnsCredits: true } => ResultStatus.Pass,
        { EarnsCredits: false } => ResultStatus.Fail,
        { GradeCode: "N/A" } => ResultStatus.Exempted,
        _ => ResultStatus.Incomplete,
    };
}
