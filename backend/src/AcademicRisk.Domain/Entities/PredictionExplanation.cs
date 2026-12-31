namespace AcademicRisk.Domain.Entities;

public class PredictionExplanation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid RiskPredictionId { get; set; }
    public string ModelVersion { get; set; } = string.Empty;
    public string Method { get; set; } = string.Empty;
    public string OutputSpace { get; set; } = string.Empty;
    public double BaseValue { get; set; }
    public double OutputValue { get; set; }
    public string ContributionsJson { get; set; } = "[]";
    public DateTime CreatedAt { get; set; }
}
