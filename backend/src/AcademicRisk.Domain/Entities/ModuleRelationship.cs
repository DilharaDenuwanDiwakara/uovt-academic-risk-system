using AcademicRisk.Domain.Enums;

namespace AcademicRisk.Domain.Entities;

/// <summary>Used by the model only when ApprovedBy is filled in (proposal 6.6.3).</summary>
public class ModuleRelationship
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ModuleId { get; set; }
    public Module Module { get; set; } = null!;
    public Guid RelatedModuleId { get; set; }
    public Module RelatedModule { get; set; } = null!;
    public RelationshipType Type { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? ApprovedBy { get; set; }
}
