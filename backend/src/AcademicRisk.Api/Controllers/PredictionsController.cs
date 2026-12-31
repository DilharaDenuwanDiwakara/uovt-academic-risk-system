using AcademicRisk.Application.Common;
using AcademicRisk.Application.Predictions;
using AcademicRisk.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicRisk.Api.Controllers;

public record RunRequest(Guid AcademicBatchId, string ModuleCode);

/// <summary>Objective 1</summary>
[ApiController, Route("api")]
public class PredictionsController(PredictionService predictions, IMlServiceClient ml) : ControllerBase
{
    [HttpGet("model")]
    public Task<MlModelInfo> Model(CancellationToken ct) => ml.GetModelAsync(ct);

    [HttpGet("prediction-runs")]
    public Task<List<RunSummary>> Runs(CancellationToken ct) => predictions.GetRunsAsync(ct);

    [HttpPost("prediction-runs"), Authorize(Roles = $"{Roles.Admin},{Roles.Lecturer}")]
    public Task<RunSummary> Run(RunRequest request, CancellationToken ct) =>
        predictions.RunAsync(request.AcademicBatchId, request.ModuleCode, ct);

    [HttpGet("prediction-runs/{runId:guid}/predictions")]
    public Task<List<PredictionSummary>> RunPredictions(Guid runId, CancellationToken ct) =>
        predictions.GetRunPredictionsAsync(runId, ct);

    [HttpGet("predictions/{id:guid}")]
    public Task<PredictionDetail> Get(Guid id, CancellationToken ct) => predictions.GetAsync(id, ct);
}
