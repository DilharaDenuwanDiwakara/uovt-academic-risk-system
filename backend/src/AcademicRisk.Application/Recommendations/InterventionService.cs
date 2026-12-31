using System.Text.Json;
using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Recommendations;

public record InterventionView(
    Guid Id, Guid PredictionId, string StudentKey, string ModuleCode, int Semester, RiskLevel? RiskLevel, int Rank,
    string Action, string? RevisedAction, string Rationale, string RuleCode, int RuleVersion, InterventionStatus Status,
    string? Note, string? UpdatedBy, DateTime? UpdatedAt);

public record InterventionUpdate(InterventionStatus Status, string? RevisedAction, string? Note);

public record InterventionHistoryItem(string UserName, string? Detail, DateTime CreatedAt);

/// <summary>Objective 3: stores suggestions and the lecturer's decisions about them.</summary>
public class InterventionService(IAppDbContext db, IRecommendationEngine engine, ICurrentUser user)
{
    /// <summary>Creates suggestions once. Calling it again returns the same ones, so decisions are never lost.</summary>
    public async Task<List<InterventionView>> SuggestAsync(Guid predictionId, CancellationToken ct)
    {
        var prediction = await db.RiskPredictions.Include(p => p.Explanation).Include(p => p.Interventions)
            .FirstOrDefaultAsync(p => p.Id == predictionId, ct)
            ?? throw new NotFoundException($"Prediction {predictionId} not found.");
        if (prediction.RiskLevel is not { } riskLevel)
            throw new InvalidRequestException("There is no risk level for this student, so no support can be suggested.");

        if (prediction.Interventions.Count == 0)
        {
            var input = new RecommendationInput(
                riskLevel,
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(prediction.FeaturesJson)!,
                prediction.Explanation is null ? [] : JsonSerializer.Deserialize<List<MlContribution>>(prediction.Explanation.ContributionsJson)!);
            var suggestions = engine.Recommend(input, await db.RecommendationRules.AsNoTracking().ToListAsync(ct));
            var now = DateTime.UtcNow;
            db.Interventions.AddRange(suggestions.Select((s, i) => new Intervention
            {
                RiskPredictionId = predictionId, RuleCode = s.RuleCode, RuleVersion = s.RuleVersion, Rank = i + 1, Action = s.Action,
                Rationale = s.Rationale, CreatedAt = now,
            }));
            db.Audit(user, "Suggest", nameof(RiskPrediction), predictionId, $"{suggestions.Count} suggestions");
            await db.SaveChangesAsync(ct);
        }
        return await ListAsync(predictionId, null, ct);
    }

    public Task<List<InterventionView>> ListAsync(Guid? predictionId, InterventionStatus? status, CancellationToken ct) =>
        Views(db.Interventions.Where(i =>
            (predictionId == null || i.RiskPredictionId == predictionId) && (status == null || i.Status == status))).ToListAsync(ct);

    public async Task<InterventionView> UpdateAsync(Guid id, InterventionUpdate update, CancellationToken ct)
    {
        var intervention = await db.Interventions.FindAsync([id], ct) ?? throw new NotFoundException($"Intervention {id} not found.");
        if (!intervention.CanMoveTo(update.Status))
            throw new ConflictException($"Cannot change {intervention.Status} to {update.Status}.");
        var from = intervention.Status;
        intervention.Update(update.Status, update.RevisedAction, update.Note, user.UserName, DateTime.UtcNow);
        db.Audit(user, "Update", nameof(Intervention), id, JsonSerializer.Serialize(new
        {
            from = from.ToString(), to = update.Status.ToString(), revisedAction = update.RevisedAction, note = update.Note,
        }));
        await db.SaveChangesAsync(ct);
        return await Views(db.Interventions.Where(i => i.Id == id)).SingleAsync(ct);
    }

    public async Task<List<InterventionHistoryItem>> HistoryAsync(Guid id, CancellationToken ct)
    {
        var entityId = id.ToString();
        return await db.AuditEntries.Where(a => a.Entity == nameof(Intervention) && a.EntityId == entityId)
            .OrderBy(a => a.Id).Select(a => new InterventionHistoryItem(a.UserName, a.Detail, a.CreatedAt)).ToListAsync(ct);
    }

    private static IQueryable<InterventionView> Views(IQueryable<Intervention> query) =>
        query.OrderByDescending(i => i.CreatedAt).ThenBy(i => i.RiskPredictionId).ThenBy(i => i.Rank).Select(i => new InterventionView(
            i.Id, i.RiskPredictionId, i.RiskPrediction.Student.StudentKey,
            i.RiskPrediction.PredictionRun.CurriculumModule.Module.Code, i.RiskPrediction.PredictionRun.CurriculumModule.SemesterNumber,
            i.RiskPrediction.RiskLevel, i.Rank, i.Action, i.RevisedAction, i.Rationale, i.RuleCode, i.RuleVersion, i.Status,
            i.Note, i.UpdatedBy, i.UpdatedAt));
}
