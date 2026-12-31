using AcademicRisk.Application.Common;
using AcademicRisk.Application.Explanations;
using Microsoft.AspNetCore.Mvc;

namespace AcademicRisk.Api.Controllers;

/// <summary>Objective 2</summary>
[ApiController, Route("api")]
public class ExplanationsController(ExplanationService explanations) : ControllerBase
{
    [HttpGet("predictions/{predictionId:guid}/explanation")]
    public Task<MlExplanationResponse> Get(Guid predictionId, CancellationToken ct) => explanations.GetAsync(predictionId, ct);
}
