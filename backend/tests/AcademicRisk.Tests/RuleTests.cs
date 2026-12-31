using System.Text.Json;
using AcademicRisk.Application.Common;
using AcademicRisk.Application.Recommendations;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Tests;

public class RecommendationEngineTests
{
    private static readonly StarterRecommendationEngine Engine = new();

    private static RecommendationRule Rule(string code, int priority = 1, RiskLevel risk = RiskLevel.Low, string? approvedBy = "Lecturer") => new()
    {
        Code = code, Feature = "previous_cgpa", Operator = RuleOperator.LessThan, Threshold = 2.5,
        MinimumRiskLevel = risk, Action = $"Action {code}", Priority = priority, ApprovedBy = approvedBy,
    };

    private static string[] Codes(string features, RiskLevel risk, params RecommendationRule[] rules) =>
        [.. Engine.Recommend(new RecommendationInput(risk, JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(features)!, []), rules)
            .Select(r => r.RuleCode)];

    [Fact]
    public void Returns_three_at_most_in_priority_order() =>
        Assert.Equal(["A", "B", "C"], Codes("""{"previous_cgpa":2.0}""", RiskLevel.High, Rule("D", 4), Rule("B", 2), Rule("A", 1), Rule("C", 3)));

    [Theory]
    [InlineData("""{"previous_cgpa":2.5}""", RiskLevel.High)] // not below the threshold
    [InlineData("""{"previous_cgpa":null}""", RiskLevel.High)] // unknown value
    [InlineData("""{"previous_cgpa":2.0}""", RiskLevel.Low)] // risk too low
    public void Rule_does_not_apply(string features, RiskLevel risk) => Assert.Empty(Codes(features, risk, Rule("A", 1, RiskLevel.Medium)));

    [Fact]
    public void Unapproved_rules_are_never_used() => Assert.Empty(Codes("""{"previous_cgpa":2.0}""", RiskLevel.High, Rule("A", approvedBy: null)));
}

public class PeriodTests
{
    [Theory]
    [InlineData(2025, 1, "2025-1")]
    [InlineData(2024, 4, "2025-2")]
    [InlineData(2023, 5, "2025-1")]
    public void Period_and_semester_convert_both_ways(int intakeYear, int semester, string period)
    {
        Assert.Equal(period, Period.For(intakeYear, semester));
        Assert.Equal(semester, Period.SemesterIn(intakeYear, period));
    }
}
