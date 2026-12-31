using System.Globalization;
using AcademicRisk.Application.Auth;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using AcademicRisk.Infrastructure.Import;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Infrastructure.Persistence.Seed;

public record SeedUser(string UserName, string Password, string Role);

/// <summary>Fills what is still missing so the app can run on a developer's computer. Never overwrites a value.</summary>
public class LocalDataSeeder(AcademicRiskDbContext db, IPasswordService passwords)
{
    public const string SampleNote = "SAMPLE grade point, not approved by the department";

    public async Task SeedUsersAsync(IEnumerable<SeedUser> users)
    {
        foreach (var seed in users)
        {
            if (await db.AppUsers.AnyAsync(u => u.UserName == seed.UserName)) continue;
            var user = new AppUser { UserName = seed.UserName, Role = seed.Role };
            user.PasswordHash = passwords.Hash(user, seed.Password);
            db.AppUsers.Add(user);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Adds sample grade points, module relationships and rules from datasets/reference.
    /// Run it after Uovt2022CurriculumSeeder. Turn it off once the department has approved real values.
    /// </summary>
    public async Task SeedSamplePlaceholdersAsync(string referencePath)
    {
        List<T> Read<T>(string name, Func<Func<string, string>, T> map)
        {
            using var file = File.OpenRead(Path.Combine(referencePath, name));
            return CsvFiles.Read(file, [], (_, get) => map(get));
        }

        var points = Read("grades.csv", get => (Grade: get("grade"), Point: get("sample_grade_point")))
            .Where(g => g.Point != "").ToDictionary(g => g.Grade, g => Number(g.Point));
        foreach (var grade in await db.GradeDefinitions.Where(g => g.GradePoint == null).ToListAsync())
        {
            if (!points.TryGetValue(grade.GradeCode, out var point)) continue;
            grade.GradePoint = point;
            grade.Description ??= SampleNote;
        }

        if (!await db.ModuleRelationships.AnyAsync())
        {
            var modules = await db.Modules.ToDictionaryAsync(m => m.Code, m => m.Id);
            db.ModuleRelationships.AddRange(Read("module_relationships.csv", get => new ModuleRelationship
            {
                ModuleId = modules[get("module_code")], RelatedModuleId = modules[get("related_module_code")],
                Type = Enum.Parse<RelationshipType>(get("type")), Source = get("source"), ApprovedBy = TextOrNull(get("approved_by")),
            }));
        }
        if (!await db.RecommendationRules.AnyAsync())
            db.RecommendationRules.AddRange(Read("recommendation_rules.csv", get => new RecommendationRule
            {
                Code = get("code"), Feature = get("feature"), Operator = Enum.Parse<RuleOperator>(get("operator")),
                Threshold = (double)Number(get("threshold")), MinimumRiskLevel = Enum.Parse<RiskLevel>(get("minimum_risk")),
                Priority = int.Parse(get("priority")), Action = get("action"), ApprovedBy = TextOrNull(get("approved_by")),
            }));
        await db.SaveChangesAsync();
    }

    private static decimal Number(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static string? TextOrNull(string value) => value == "" ? null : value;
}
