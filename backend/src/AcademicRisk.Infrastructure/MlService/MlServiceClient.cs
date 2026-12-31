using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AcademicRisk.Application.Common;

namespace AcademicRisk.Infrastructure.MlService;

public class MlServiceClient(HttpClient http) : IMlServiceClient
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public Task<MlModelInfo> GetModelAsync(CancellationToken ct) =>
        SendAsync<MlModelInfo>(new HttpRequestMessage(HttpMethod.Get, "v1/model"), ct);

    public Task<MlPredictionResponse> PredictAsync(MlPredictionRequest request, CancellationToken ct) =>
        SendAsync<MlPredictionResponse>(Post("v1/predictions", request), ct);

    public Task<MlExplanationResponse> ExplainAsync(MlExplanationRequest request, CancellationToken ct) =>
        SendAsync<MlExplanationResponse>(Post("v1/explanations", request), ct);

    private static HttpRequestMessage Post<T>(string path, T body) =>
        new(HttpMethod.Post, path) { Content = JsonContent.Create(body, options: Json) };

    private async Task<T> SendAsync<T>(HttpRequestMessage request, CancellationToken ct)
    {
        try
        {
            using var response = await http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Conflict)
                throw new ConflictException("This prediction was made with another model version. Run the prediction again.");
            if (!response.IsSuccessStatusCode)
                throw new MlServiceException($"The ML service returned {(int)response.StatusCode}.");
            return await response.Content.ReadFromJsonAsync<T>(Json, ct) ?? throw new MlServiceException("The ML service returned nothing.");
        }
        catch (HttpRequestException error)
        {
            throw new MlServiceException("The ML service is not reachable.", error);
        }
        catch (TaskCanceledException error) when (!ct.IsCancellationRequested)
        {
            throw new MlServiceException("The ML service took too long to answer.", error);
        }
        catch (JsonException error)
        {
            throw new MlServiceException("The ML service answer does not match the contract.", error);
        }
    }
}
