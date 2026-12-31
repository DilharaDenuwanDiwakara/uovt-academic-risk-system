using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Common;

public interface IAppDbContext
{
    DbSet<AcademicProgramme> AcademicProgrammes { get; }
    DbSet<Curriculum> Curricula { get; }
    DbSet<AcademicBatch> AcademicBatches { get; }
    DbSet<Student> Students { get; }
    DbSet<AcademicPeriod> AcademicPeriods { get; }
    DbSet<Module> Modules { get; }
    DbSet<CurriculumModule> CurriculumModules { get; }
    DbSet<GradeDefinition> GradeDefinitions { get; }
    DbSet<StudentModuleEnrollment> StudentModuleEnrollments { get; }
    DbSet<StudentModuleResult> StudentModuleResults { get; }
    DbSet<ModuleRelationship> ModuleRelationships { get; }
    DbSet<PredictionRun> PredictionRuns { get; }
    DbSet<RiskPrediction> RiskPredictions { get; }
    DbSet<PredictionExplanation> PredictionExplanations { get; }
    DbSet<RecommendationRule> RecommendationRules { get; }
    DbSet<Intervention> Interventions { get; }
    DbSet<AppUser> AppUsers { get; }
    DbSet<AuditEntry> AuditEntries { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}

/// <summary>The signed-in user.</summary>
public interface ICurrentUser
{
    string UserName { get; }
}

public static class AuditExtensions
{
    /// <summary>Adds an audit row. It is saved together with the change itself.</summary>
    public static void Audit(this IAppDbContext db, ICurrentUser user, string action, string entity, object? id, string? detail = null) =>
        db.AuditEntries.Add(new AuditEntry
        {
            UserName = user.UserName, Action = action, Entity = entity,
            EntityId = id?.ToString(), Detail = detail, CreatedAt = DateTime.UtcNow,
        });
}
