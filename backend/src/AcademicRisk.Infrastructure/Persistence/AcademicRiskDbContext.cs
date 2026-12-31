using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Infrastructure.Persistence
{
    public sealed class AcademicRiskDbContext(DbContextOptions<AcademicRiskDbContext> options) : DbContext(options), IAppDbContext
    {
        public DbSet<AcademicProgramme> AcademicProgrammes => Set<AcademicProgramme>();
        public DbSet<Curriculum> Curricula => Set<Curriculum>();
        public DbSet<AcademicBatch> AcademicBatches => Set<AcademicBatch>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<AcademicPeriod> AcademicPeriods => Set<AcademicPeriod>();
        public DbSet<Module> Modules => Set<Module>();
        public DbSet<CurriculumModule> CurriculumModules => Set<CurriculumModule>();
        public DbSet<GradeDefinition> GradeDefinitions => Set<GradeDefinition>();
        public DbSet<StudentModuleEnrollment> StudentModuleEnrollments => Set<StudentModuleEnrollment>();
        public DbSet<StudentModuleResult> StudentModuleResults => Set<StudentModuleResult>();
        public DbSet<ModuleRelationship> ModuleRelationships => Set<ModuleRelationship>();
        public DbSet<PredictionRun> PredictionRuns => Set<PredictionRun>();
        public DbSet<RiskPrediction> RiskPredictions => Set<RiskPrediction>();
        public DbSet<PredictionExplanation> PredictionExplanations => Set<PredictionExplanation>();
        public DbSet<RecommendationRule> RecommendationRules => Set<RecommendationRule>();
        public DbSet<Intervention> Interventions => Set<Intervention>();
        public DbSet<AppUser> AppUsers => Set<AppUser>();
        public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfigurationsFromAssembly(typeof(AcademicRiskDbContext).Assembly);
        }
    }
}
