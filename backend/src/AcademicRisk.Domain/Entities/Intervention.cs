using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Domain.Entities;

public class Intervention
{
    private static readonly Dictionary<InterventionStatus, InterventionStatus[]> AllowedMoves = new()
    {
        [InterventionStatus.Suggested] = [InterventionStatus.Accepted, InterventionStatus.Dismissed],
        [InterventionStatus.Accepted] = [InterventionStatus.InProgress, InterventionStatus.Dismissed],
        [InterventionStatus.InProgress] = [InterventionStatus.Completed, InterventionStatus.Dismissed],
        [InterventionStatus.Completed] = [],
        [InterventionStatus.Dismissed] = [],
    };

    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RiskPredictionId { get; set; }
    public RiskPrediction RiskPrediction { get; set; } = null!;
    public string RuleCode { get; set; } = string.Empty;
    public int RuleVersion { get; set; }
    public int Rank { get; set; }
    public string Action { get; set; } = string.Empty;
    public string Rationale { get; set; } = string.Empty;
    public InterventionStatus Status { get; private set; } = InterventionStatus.Suggested;
    /// <summary>The lecturer's own wording, when they changed the suggested action.</summary>
    public string? RevisedAction { get; private set; }
    public string? Note { get; private set; }
    public string? UpdatedBy { get; private set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; private set; }

    public bool CanMoveTo(InterventionStatus status) => status == Status || AllowedMoves[Status].Contains(status);

    public void Update(InterventionStatus status, string? revisedAction, string? note, string user, DateTime now)
    {
        if (!CanMoveTo(status))
            throw new InvalidOperationException($"Cannot change {Status} to {status}.");
        Status = status;
        RevisedAction = string.IsNullOrWhiteSpace(revisedAction) ? RevisedAction : revisedAction.Trim();
        Note = string.IsNullOrWhiteSpace(note) ? Note : note.Trim();
        UpdatedBy = user;
        UpdatedAt = now;
    }
}
