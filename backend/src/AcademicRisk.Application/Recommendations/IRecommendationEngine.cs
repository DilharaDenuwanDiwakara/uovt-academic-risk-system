using System.Text.Json;
using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Application.Recommendations;

/// <param name="Contributions">Empty when the prediction has not been explained yet.</param>
public record RecommendationInput(
    RiskLevel RiskLevel, IReadOnlyDictionary<string, JsonElement> Features, IReadOnlyList<MlContribution> Contributions);

public record Recommendation(string RuleCode, int RuleVersion, string Action, string Rationale);

public interface IRecommendationEngine
{
    /// <summary>Returns the best suggestions first, three at most.</summary>
    IReadOnlyList<Recommendation> Recommend(RecommendationInput input, IEnumerable<RecommendationRule> rules);
}
