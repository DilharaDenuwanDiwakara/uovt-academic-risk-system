using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Domain.Entities;

public class RiskPrediction
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid PredictionRunId { get; set; }
    public PredictionRun PredictionRun { get; set; } = null!;
    public Guid StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public PredictionStatus Status { get; set; }
    public double? Probability { get; set; }
    public RiskLevel? RiskLevel { get; set; }
    public List<string> Reasons { get; set; } = [];
    /// <summary>The exact inputs the model used. Explanations and rules read these.</summary>
    public string FeaturesJson { get; set; } = "{}";
    public PredictionExplanation? Explanation { get; set; }
    public ICollection<Intervention> Interventions { get; set; } = new List<Intervention>();
}
