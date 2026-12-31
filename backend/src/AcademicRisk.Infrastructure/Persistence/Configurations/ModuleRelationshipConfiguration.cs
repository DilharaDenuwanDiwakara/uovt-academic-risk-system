using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AcademicRisk.Infrastructure.Persistence.Configurations;

public sealed class ModuleRelationshipConfiguration : IEntityTypeConfiguration<ModuleRelationship>
{
    public void Configure(EntityTypeBuilder<ModuleRelationship> b)
    {
        b.ToTable("module_relationships");

        b.HasKey(x => x.Id);

        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Source).HasMaxLength(250).IsRequired();
        b.Property(x => x.ApprovedBy).HasMaxLength(100);

        b.HasIndex(x => new { x.ModuleId, x.RelatedModuleId, x.Type }).IsUnique();

        b.HasOne(x => x.Module).WithMany().HasForeignKey(x => x.ModuleId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.RelatedModule).WithMany().HasForeignKey(x => x.RelatedModuleId).OnDelete(DeleteBehavior.Restrict);
    }
}
