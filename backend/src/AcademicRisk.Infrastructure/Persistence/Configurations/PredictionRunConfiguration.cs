using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class PredictionRunConfiguration : IEntityTypeConfiguration<PredictionRun>
{
    public void Configure(EntityTypeBuilder<PredictionRun> b)
    {
        b.ToTable("prediction_runs");

        b.HasKey(x => x.Id);

        b.Property(x => x.ModelVersion).HasMaxLength(100).IsRequired();
        b.Property(x => x.FeatureVersion).HasMaxLength(50).IsRequired();
        b.Property(x => x.CreatedBy).HasMaxLength(100).IsRequired();

        b.HasIndex(x => x.CreatedAt);

        b.HasOne(x => x.AcademicBatch).WithMany().HasForeignKey(x => x.AcademicBatchId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CurriculumModule).WithMany().HasForeignKey(x => x.CurriculumModuleId).OnDelete(DeleteBehavior.Restrict);
    }
}
