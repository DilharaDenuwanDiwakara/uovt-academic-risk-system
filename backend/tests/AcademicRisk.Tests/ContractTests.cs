using System.Text.Json;
using System.Text.Json.Serialization;
using AcademicRisk.Application.Common;
using AcademicRisk.Infrastructure.MlService;

namespace AcademicRisk.Tests;

/// <summary>The same samples are tested in ml-service/tests/test_api.py, so both sides stay in step.</summary>
public class ContractTests
{
    private static readonly JsonSerializerOptions Strict = new(MlServiceClient.Json)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
    };

    [Theory]
    [InlineData("prediction-request", typeof(MlPredictionRequest))]
    [InlineData("prediction-response", typeof(MlPredictionResponse))]
    [InlineData("explanation-request", typeof(MlExplanationRequest))]
    [InlineData("explanation-response", typeof(MlExplanationResponse))]
    public void Samples_match_the_records(string name, Type type)
    {
        var sample = File.ReadAllText(Path.Combine(TestPaths.Root, "docs", "contracts", $"{name}.json"));
        var value = JsonSerializer.Deserialize(sample, type, Strict);
        var written = JsonSerializer.SerializeToElement(value, type, Strict);
        Assert.True(JsonElement.DeepEquals(JsonSerializer.Deserialize<JsonElement>(sample), written));
    }
}
