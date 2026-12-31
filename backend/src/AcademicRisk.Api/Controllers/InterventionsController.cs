using AcademicRisk.Application.Recommendations;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicRisk.Api.Controllers;

/// <summary>Objective 3</summary>
[ApiController, Route("api")]
public class InterventionsController(InterventionService interventions) : ControllerBase
{
    private const string Reviewers = $"{Roles.Lecturer},{Roles.Advisor}";

    [HttpGet("interventions")]
    public Task<List<InterventionView>> List(Guid? predictionId, InterventionStatus? status, CancellationToken ct) =>
        interventions.ListAsync(predictionId, status, ct);

    [HttpPost("predictions/{predictionId:guid}/recommendations"), Authorize(Roles = Reviewers)]
    public Task<List<InterventionView>> Suggest(Guid predictionId, CancellationToken ct) => interventions.SuggestAsync(predictionId, ct);

    [HttpPatch("interventions/{id:guid}"), Authorize(Roles = Reviewers)]
    public Task<InterventionView> Update(Guid id, InterventionUpdate update, CancellationToken ct) => interventions.UpdateAsync(id, update, ct);

    [HttpGet("interventions/{id:guid}/history")]
    public Task<List<InterventionHistoryItem>> History(Guid id, CancellationToken ct) => interventions.HistoryAsync(id, ct);
}
