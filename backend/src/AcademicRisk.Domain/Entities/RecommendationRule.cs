using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Domain.Entities;

/// <summary>"When [Feature] [Operator] [Threshold] and risk is at least [MinimumRiskLevel], suggest [Action]."</summary>
public class RecommendationRule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = string.Empty;
    public int Version { get; set; } = 1;
    /// <summary>A feature name from ml-service/app/features.py.</summary>
    public string Feature { get; set; } = string.Empty;
    public RuleOperator Operator { get; set; }
    public double Threshold { get; set; }
    public RiskLevel MinimumRiskLevel { get; set; }
    public string Action { get; set; } = string.Empty;
    /// <summary>1 is shown first.</summary>
    public int Priority { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Rules without an approver are never used.</summary>
    public string? ApprovedBy { get; set; }
}
