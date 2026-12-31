using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class RiskPredictionConfiguration : IEntityTypeConfiguration<RiskPrediction>
{
    public void Configure(EntityTypeBuilder<RiskPrediction> b)
    {
        b.ToTable("risk_predictions");

        b.HasKey(x => x.Id);

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
        b.Property(x => x.RiskLevel).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.FeaturesJson).HasColumnType("jsonb");

        b.HasIndex(x => new { x.PredictionRunId, x.StudentId }).IsUnique();

        b.HasOne(x => x.PredictionRun).WithMany(x => x.Predictions).HasForeignKey(x => x.PredictionRunId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Explanation).WithOne().HasForeignKey<PredictionExplanation>(x => x.RiskPredictionId).OnDelete(DeleteBehavior.Restrict);
    }
}
