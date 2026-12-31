using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class InterventionConfiguration : IEntityTypeConfiguration<Intervention>
{
    public void Configure(EntityTypeBuilder<Intervention> b)
    {
        b.ToTable("interventions");

        b.HasKey(x => x.Id);

        b.Property(x => x.RuleCode).HasMaxLength(50).IsRequired();
        b.Property(x => x.Action).HasMaxLength(500).IsRequired();
        b.Property(x => x.RevisedAction).HasMaxLength(500);
        b.Property(x => x.Rationale).HasMaxLength(500).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Note).HasMaxLength(1000);
        b.Property(x => x.UpdatedBy).HasMaxLength(100);

        b.HasIndex(x => new { x.RiskPredictionId, x.Rank }).IsUnique();

        b.HasOne(x => x.RiskPrediction).WithMany(x => x.Interventions).HasForeignKey(x => x.RiskPredictionId).OnDelete(DeleteBehavior.Restrict);
    }
}
