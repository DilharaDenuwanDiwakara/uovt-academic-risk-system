namespace AcademicRisk.Domain.Entities;

/// <summary>One "predict this module for this batch" request. Older runs are kept as history.</summary>
public class PredictionRun
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AcademicBatchId { get; set; }
    public AcademicBatch AcademicBatch { get; set; } = null!;
    public Guid CurriculumModuleId { get; set; }
    public CurriculumModule CurriculumModule { get; set; } = null!;
    public string ModelVersion { get; set; } = string.Empty;
    public string FeatureVersion { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public ICollection<RiskPrediction> Predictions { get; set; } = new List<RiskPrediction>();
}
