using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using System.Text.Json;
using AcademicRisk.Application.Auth;
using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Enums;
using AcademicRisk.Infrastructure.MlService;
using AcademicRisk.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AcademicRisk.Tests;

public static class TestPaths
{
    public static string Root { get; } = Path.GetFullPath("../../..", Folder());

    private static string Folder([CallerFilePath] string file = "") => Path.GetDirectoryName(file)!;
}

/// <summary>Runs the real API on its own PostgreSQL database, with a fake ML service.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Dropped and created again on every test run. It is never the development database.
    private const string DatabaseName = "academic_risk_tests";

    private static readonly string Connection =
        $"{Environment.GetEnvironmentVariable("TEST_DB_SERVER") ?? "Host=localhost;Port=5432;Username=academic;Password=local-dev-only"};Database={DatabaseName}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not "Development", so your own user secrets and appsettings.Development.json are never read here.
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:AcademicRisk", Connection);
        builder.UseSetting("MlService:Url", "http://not-used/");
        builder.UseSetting("Jwt:Key", "a-key-that-is-only-used-by-the-tests");
        builder.UseSetting("SeedData:MigrateOnStart", "true");
        builder.UseSetting("SeedData:Uovt2022Curriculum", "true");
        builder.UseSetting("SeedData:SamplePlaceholders", "true");
        builder.UseSetting("SeedData:ReferencePath", Path.Combine(TestPaths.Root, "datasets", "reference"));
        string[] roles = ["Admin", "Lecturer", "Advisor"];
        for (var i = 0; i < roles.Length; i++)
        {
            builder.UseSetting($"SeedData:Users:{i}:UserName", roles[i].ToLowerInvariant());
            builder.UseSetting($"SeedData:Users:{i}:Password", $"{roles[i].ToLowerInvariant()}-local");
            builder.UseSetting($"SeedData:Users:{i}:Role", roles[i]);
        }
        builder.ConfigureTestServices(s => s.Replace(ServiceDescriptor.Singleton<IMlServiceClient, FakeMlService>()));
    }

    public async Task InitializeAsync()
    {
        await using var db = new AcademicRiskDbContext(new DbContextOptionsBuilder<AcademicRiskDbContext>().UseNpgsql(Connection).Options);
        await db.Database.EnsureDeletedAsync();
    }

    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;

    public async Task<HttpClient> LoginAsync(string user)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/login", new { userName = user, password = $"{user}-local" });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResult>(MlServiceClient.Json);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.Token);
        return client;
    }
}

/// <summary>Students with earlier results are high risk. Students without any get no prediction.</summary>
public class FakeMlService : IMlServiceClient
{
    public MlPredictionRequest? LastRequest { get; private set; }

    public Task<MlModelInfo> GetModelAsync(CancellationToken ct) => throw new NotSupportedException();

    public Task<MlPredictionResponse> PredictAsync(MlPredictionRequest request, CancellationToken ct)
    {
        LastRequest = request;
        return Task.FromResult(new MlPredictionResponse("fake-1", "features-v1", [.. request.Items.Select(i =>
        {
            var known = i.History.Count > 0;
            return new MlPredictionResult(i.StudentKey, i.Target.Code,
                known ? PredictionStatus.Predicted : PredictionStatus.InsufficientEvidence,
                known ? 0.8 : null, known ? RiskLevel.High : null, known ? [] : ["No earlier graded results."],
                JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"previous_cgpa":1.5,"related_grade_mean":1.0}""")!);
        })]));
    }

    public Task<MlExplanationResponse> ExplainAsync(MlExplanationRequest request, CancellationToken ct) =>
        Task.FromResult(new MlExplanationResponse(request.ModelVersion, "fake", "log_odds", -1, 1,
            [new MlContribution("previous_cgpa", "Previous cumulative GPA", request.Features["previous_cgpa"], 2)]));
}
