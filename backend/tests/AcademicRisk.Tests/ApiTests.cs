using System.Net;
using System.Net.Http.Json;
using System.Text;
using AcademicRisk.Api.Controllers;
using AcademicRisk.Application.Common;
using AcademicRisk.Application.Data;
using AcademicRisk.Application.Predictions;
using AcademicRisk.Application.Recommendations;
using AcademicRisk.Domain.Enums;
using AcademicRisk.Infrastructure.MlService;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicRisk.Tests;

/// <summary>Needs PostgreSQL. Start it with: docker compose up -d db</summary>
public class ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Header = "student_key,batch_code,intake_year,period,module_code,grade,attempt\n";

    private static MultipartFormDataContent Csv(string rows) =>
        new() { { new ByteArrayContent(Encoding.UTF8.GetBytes(Header + rows)), "file", "results.csv" } };

    private static async Task<T> Read<T>(HttpResponseMessage response, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.True(response.StatusCode == expected, $"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>(MlServiceClient.Json))!;
    }

    [Fact]
    public async Task Import_to_intervention()
    {
        var admin = await factory.LoginAsync("admin");
        var lecturer = await factory.LoginAsync("lecturer");
        // FLOW-1 also has a result in the target period, which must not reach the model.
        const string rows = "FLOW-1,FLOW,2030,2030-1,IT104021,F(ET),1\nFLOW-1,FLOW,2030,2030-2,IT202011,A,1\nFLOW-2,FLOW,2030,2030-2,IT202011,B,1\n";
        Assert.Equal(3, (await Read<ImportReport>(await admin.PostAsync("api/data/results", Csv(rows)))).RowsAdded);
        Assert.Equal(3, (await Read<ImportReport>(await admin.PostAsync("api/data/results", Csv(rows)))).RowsAlreadyStored);

        var batch = (await Read<List<BatchView>>(await lecturer.GetAsync("api/batches"))).Single(b => b.BatchCode == "FLOW");
        Assert.Equal((2, 2), (batch.Students, batch.LatestSemester));
        Assert.Equal(49, (await Read<List<ModuleView>>(await lecturer.GetAsync($"api/batches/{batch.Id}/modules"))).Count);

        var run = await Read<RunSummary>(await lecturer.PostAsJsonAsync("api/prediction-runs", new { academicBatchId = batch.Id, moduleCode = "IT204041" }));
        Assert.Equal((1, 1), (run.High, run.InsufficientEvidence));
        var sent = ((FakeMlService)factory.Services.GetRequiredService<IMlServiceClient>()).LastRequest!.Items[0];
        var history = Assert.Single(sent.History);
        Assert.Equal(("IT104021", "2030-1", ResultStatus.Fail, 0m), (history.ModuleCode, history.Period, history.Outcome, history.GradePoint));
        Assert.Equal("2030-2", sent.Target.Period);
        Assert.Equal(["IT104021"], sent.Target.RelatedModuleCodes);

        var predictions = await Read<List<PredictionSummary>>(await lecturer.GetAsync($"api/prediction-runs/{run.Id}/predictions"));
        Assert.Equal(["FLOW-1", "FLOW-2"], predictions.Select(p => p.StudentKey));
        var url = $"api/predictions/{predictions[0].Id}";
        Assert.Single((await Read<PredictionDetail>(await lecturer.GetAsync(url))).History);

        for (var i = 0; i < 2; i++) // the second time comes from the database
            Assert.Equal(2, (await Read<MlExplanationResponse>(await lecturer.GetAsync($"{url}/explanation"))).Contributions[0].Contribution);

        var suggestions = await Read<List<InterventionView>>(await lecturer.PostAsync($"{url}/recommendations", null));
        Assert.Equal(["WEAK_RELATED", "LOW_GPA"], suggestions.Select(s => s.RuleCode));

        var item = $"api/interventions/{suggestions[0].Id}";
        await Read<object>(await lecturer.PatchAsJsonAsync(item, new { status = "Completed" }), HttpStatusCode.Conflict);
        var accepted = await Read<InterventionView>(await lecturer.PatchAsJsonAsync(item, new { status = "Accepted", note = "Agreed, \"start\" now" }));
        Assert.Equal((InterventionStatus.Accepted, "lecturer"), (accepted.Status, accepted.UpdatedBy));
        Assert.Single(await Read<List<InterventionHistoryItem>>(await lecturer.GetAsync($"{item}/history")));
        Assert.Equal(2, (await Read<List<InterventionView>>(await lecturer.PostAsync($"{url}/recommendations", null))).Count);

        await Read<object>(await lecturer.GetAsync($"api/predictions/{predictions[1].Id}/explanation"), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Import_with_errors_saves_nothing()
    {
        var admin = await factory.LoginAsync("admin");
        const string rows = "BAD-1,BAD,2031,2031-1,IT104021,A,1\nBAD-1,BAD,2031,2031-1,IT104021,B,1\nBAD-2,BAD,2031,2031-3,NOPE,Z,0\nBAD-2,BAD,2031,2031-1,IT204041,A,1\n";
        var report = await Read<ImportReport>(await admin.PostAsync("api/data/results", Csv(rows)), HttpStatusCode.UnprocessableEntity);
        Assert.Equal([3, 4, 4, 4, 4, 5], report.Errors.Select(e => e.Line));
        Assert.Equal(0, report.RowsAdded);
        Assert.Equal(1, (await Read<ImportReport>(await admin.PostAsync("api/data/results", Csv("BAD-1,BAD,2031,2031-1,IT104021,B,1\n")))).RowsAdded);
    }

    [Fact]
    public async Task Access_is_limited_by_role()
    {
        var anonymous = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync("api/batches")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await anonymous.PostAsJsonAsync("api/auth/login", new { userName = "admin", password = "wrong" })).StatusCode);

        var advisor = await factory.LoginAsync("advisor");
        Assert.Equal(HttpStatusCode.OK, (await advisor.GetAsync("api/batches")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await advisor.PostAsync("api/data/results", Csv(""))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await advisor.PostAsJsonAsync("api/prediction-runs", new { academicBatchId = Guid.NewGuid(), moduleCode = "IT204041" })).StatusCode);
    }

    /// <summary>The ML service trains with these files, so they must say the same as the curriculum seeder.</summary>
    [Fact]
    public async Task Reference_files_match_the_seeded_curriculum()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<IAppDbContext>();
        string[] Lines(string name) => [.. File.ReadAllLines(Path.Combine(TestPaths.Root, "datasets", "reference", name)).Skip(1).Order()];

        var modules = await db.CurriculumModules.Include(m => m.Module).ToListAsync();
        Assert.Equal(Lines("modules.csv"), modules
            .Select(m => $"{m.Module.Code},{m.Module.Title},{m.SemesterNumber},{m.Credits},{m.ModuleType},{m.GpaClassification}").Order());

        var grades = await db.GradeDefinitions.ToListAsync();
        Assert.Equal(Lines("grades.csv").Select(l => l[..l.LastIndexOf(',')]).Order(),
            grades.Select(g => $"{g.GradeCode},{ResultImportService.StatusFor(g)}").Order());
    }
}
