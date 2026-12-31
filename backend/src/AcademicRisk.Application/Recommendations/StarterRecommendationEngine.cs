using System.Globalization;
using System.Text.Json;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Application.Recommendations;

/// <summary>
/// Objective 3 starts here. STARTER VERSION: checks each rule on its own and sorts by the fixed priority.
/// Member 3 adds multi-factor ranking, conflict handling and the use of explanation contributions,
/// either here or in a new class registered in Application/DependencyInjection.cs.
/// </summary>
public class StarterRecommendationEngine : IRecommendationEngine
{
    public const int MaximumSuggestions = 3;

    public IReadOnlyList<Recommendation> Recommend(RecommendationInput input, IEnumerable<RecommendationRule> rules) =>
        [.. rules
            .Where(r => r.IsActive && !string.IsNullOrWhiteSpace(r.ApprovedBy) && input.RiskLevel >= r.MinimumRiskLevel)
            .Select(r => (Rule: r, Value: NumberOrNull(input.Features, r.Feature)))
            .Where(x => x.Value is { } value && Matches(x.Rule, value))
            .OrderBy(x => x.Rule.Priority).ThenBy(x => x.Rule.Code)
            .DistinctBy(x => x.Rule.Action)
            .Take(MaximumSuggestions)
            .Select(x => new Recommendation(x.Rule.Code, x.Rule.Version, x.Rule.Action, Rationale(x.Rule, x.Value!.Value)))];

    private static bool Matches(RecommendationRule rule, double value) => rule.Operator switch
    {
        RuleOperator.LessThan => value < rule.Threshold,
        RuleOperator.AtLeast => value >= rule.Threshold,
        _ => false,
    };

    private static double? NumberOrNull(IReadOnlyDictionary<string, JsonElement> features, string name) =>
        features.TryGetValue(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;

    private static string Rationale(RecommendationRule rule, double value) => string.Create(CultureInfo.InvariantCulture,
        $"{rule.Feature.Replace('_', ' ')} is {value:0.##} (rule: {(rule.Operator == RuleOperator.LessThan ? "below" : "at least")} {rule.Threshold:0.##})");
}
