using System.Text.Json;
using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Application.Common;

// C# side of ml-service/app/schemas.py. Change both, and docs/contracts, together.

public record MlHistoryItem(string ModuleCode, string Period, decimal Credits, bool CountsInGpa, decimal? GradePoint, ResultStatus Outcome, int Attempt);

public record MlTarget(string Code, int Semester, decimal Credits, string Period, IReadOnlyList<string> RelatedModuleCodes);

public record MlPredictionItem(string StudentKey, MlTarget Target, IReadOnlyList<MlHistoryItem> History);

public record MlPredictionRequest(IReadOnlyList<MlPredictionItem> Items);

public record MlPredictionResult(
    string StudentKey, string ModuleCode, PredictionStatus Status, double? Probability, RiskLevel? RiskLevel,
    List<string> Reasons, Dictionary<string, JsonElement> Features);

public record MlPredictionResponse(string ModelVersion, string FeatureVersion, List<MlPredictionResult> Results);

public record MlExplanationRequest(string ModelVersion, Dictionary<string, JsonElement> Features);

public record MlContribution(string Feature, string Label, JsonElement Value, double Contribution);

public record MlExplanationResponse(
    string ModelVersion, string Method, string OutputSpace, double BaseValue, double OutputValue,
    List<MlContribution> Contributions);

public record MlModelInfo(
    string ModelVersion, string FeatureVersion, string Algorithm, string TrainedOn, bool IsSynthetic, string TrainedAt,
    double FlagThreshold, double HighThreshold, Dictionary<string, Dictionary<string, double>> Metrics);

public interface IMlServiceClient
{
    Task<MlModelInfo> GetModelAsync(CancellationToken ct);
    Task<MlPredictionResponse> PredictAsync(MlPredictionRequest request, CancellationToken ct);
    Task<MlExplanationResponse> ExplainAsync(MlExplanationRequest request, CancellationToken ct);
}
