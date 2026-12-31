using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class RecommendationRuleConfiguration : IEntityTypeConfiguration<RecommendationRule>
{
    public void Configure(EntityTypeBuilder<RecommendationRule> b)
    {
        b.ToTable("recommendation_rules");

        b.HasKey(x => x.Id);

        b.Property(x => x.Code).HasMaxLength(50).IsRequired();
        b.Property(x => x.Feature).HasMaxLength(100).IsRequired();
        b.Property(x => x.Operator).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.MinimumRiskLevel).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Action).HasMaxLength(500).IsRequired();
        b.Property(x => x.ApprovedBy).HasMaxLength(100);

        b.HasIndex(x => new { x.Code, x.Version }).IsUnique();
    }
}
