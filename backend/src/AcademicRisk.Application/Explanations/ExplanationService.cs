using System.Text.Json;
using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using AcademicRisk.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Explanations;

/// <summary>Objective 2: gets an explanation from the ML service the first time, then reads the stored one.</summary>
public class ExplanationService(IAppDbContext db, IMlServiceClient ml)
{
    public async Task<MlExplanationResponse> GetAsync(Guid predictionId, CancellationToken ct)
    {
        var prediction = await db.RiskPredictions.Include(p => p.PredictionRun).Include(p => p.Explanation)
            .FirstOrDefaultAsync(p => p.Id == predictionId, ct)
            ?? throw new NotFoundException($"Prediction {predictionId} not found.");
        if (prediction.Status != PredictionStatus.Predicted)
            throw new InvalidRequestException("There is no prediction to explain for this student.");

        if (prediction.Explanation is { } stored)
            return new MlExplanationResponse(
                stored.ModelVersion, stored.Method, stored.OutputSpace, stored.BaseValue, stored.OutputValue,
                JsonSerializer.Deserialize<List<MlContribution>>(stored.ContributionsJson)!);

        var features = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(prediction.FeaturesJson)!;
        var response = await ml.ExplainAsync(new MlExplanationRequest(prediction.PredictionRun.ModelVersion, features), ct);
        db.PredictionExplanations.Add(new PredictionExplanation
        {
            RiskPredictionId = prediction.Id,
            ModelVersion = response.ModelVersion, Method = response.Method, OutputSpace = response.OutputSpace,
            BaseValue = response.BaseValue, OutputValue = response.OutputValue,
            ContributionsJson = JsonSerializer.Serialize(response.Contributions), CreatedAt = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
        return response;
    }
}
