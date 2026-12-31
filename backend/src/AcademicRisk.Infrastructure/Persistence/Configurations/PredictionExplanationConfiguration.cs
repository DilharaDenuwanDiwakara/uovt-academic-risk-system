using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class PredictionExplanationConfiguration : IEntityTypeConfiguration<PredictionExplanation>
{
    public void Configure(EntityTypeBuilder<PredictionExplanation> b)
    {
        b.ToTable("prediction_explanations");

        b.HasKey(x => x.Id);

        b.Property(x => x.ModelVersion).HasMaxLength(100).IsRequired();
        b.Property(x => x.Method).HasMaxLength(50).IsRequired();
        b.Property(x => x.OutputSpace).HasMaxLength(50).IsRequired();
        b.Property(x => x.ContributionsJson).HasColumnType("jsonb");
    }
}
