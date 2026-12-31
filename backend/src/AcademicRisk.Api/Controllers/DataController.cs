using AcademicRisk.Application.Common;
using AcademicRisk.Application.Data;
using AcademicRisk.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Api.Controllers;

public record BatchView(Guid Id, string BatchCode, int IntakeYear, int Students, int LatestSemester);

public record ModuleView(string Code, string Title, int Semester, int Credits);

public record DataSummary(int Students, int Results, int Batches);

/// <summary>Shared by all objectives</summary>
[ApiController, Route("api")]
public class DataController(IAppDbContext db, ResultImportService imports) : ControllerBase
{
    /// <summary>LatestSemester is the last semester with results, or 0.</summary>
    [HttpGet("batches")]
    public Task<List<BatchView>> Batches(CancellationToken ct) =>
        db.AcademicBatches.OrderByDescending(b => b.IntakeYear).ThenBy(b => b.BatchCode).Select(b => new BatchView(
            b.Id, b.BatchCode, b.IntakeYear, b.Students.Count,
            b.AcademicPeriods.Where(p => p.ExaminationResults.Any()).Max(p => (int?)p.SemesterNumber) ?? 0)).ToListAsync(ct);

    [HttpGet("batches/{id:guid}/modules")]
    public Task<List<ModuleView>> Modules(Guid id, CancellationToken ct) =>
        db.CurriculumModules.Where(m => m.Curriculum.AcademicBatches.Any(b => b.Id == id))
            .OrderBy(m => m.SemesterNumber).ThenBy(m => m.Module.Code)
            .Select(m => new ModuleView(m.Module.Code, m.Module.Title, m.SemesterNumber, m.Credits)).ToListAsync(ct);

    [HttpGet("data/summary")]
    public async Task<DataSummary> Summary(CancellationToken ct) => new(
        await db.Students.CountAsync(ct), await db.StudentModuleResults.CountAsync(ct), await db.AcademicBatches.CountAsync(ct));

    /// <summary>Returns the report with status 422 when rows have errors. In that case nothing is saved.</summary>
    [HttpPost("data/results"), Authorize(Roles = Roles.Admin), RequestSizeLimit(20_000_000)]
    public async Task<ActionResult<ImportReport>> Import(IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        var report = await imports.ImportAsync(stream, ct);
        return report.Errors.Count > 0 ? UnprocessableEntity(report) : report;
    }
}
