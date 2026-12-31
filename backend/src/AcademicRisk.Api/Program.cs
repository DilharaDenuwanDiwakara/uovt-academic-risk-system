using System.Text.Json.Serialization;
using AcademicRisk.Api;
using AcademicRisk.Application;
using AcademicRisk.Application.Common;
using AcademicRisk.Infrastructure;
using AcademicRisk.Infrastructure.Auth;
using AcademicRisk.Infrastructure.Persistence;
using AcademicRisk.Infrastructure.Persistence.Seed;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var jwt = JwtOptions.From(builder.Configuration);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
{
    o.MapInboundClaims = false;
    o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = jwt.Issuer, ValidAudience = jwt.Issuer, IssuerSigningKey = jwt.CreateSecurityKey(),
        NameClaimType = "name", RoleClaimType = "role",
    };
});
// Every endpoint needs a login unless it says [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

await PrepareDatabaseAsync(app);

app.UseExceptionHandler();
// In development the frontend calls the http address, so a redirect would break it.
if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
if (app.Environment.IsDevelopment()) app.MapOpenApi().AllowAnonymous();
app.MapControllers();
app.MapGet("/health", () => new { status = "healthy" }).AllowAnonymous();

app.Run();

// Each step is off unless a setting turns it on. See appsettings.Development.example.json.
static async Task PrepareDatabaseAsync(WebApplication app)
{
    var settings = app.Configuration.GetSection("SeedData");
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AcademicRiskDbContext>();
    var local = scope.ServiceProvider.GetRequiredService<LocalDataSeeder>();

    if (settings.GetValue<bool>("MigrateOnStart"))
        await db.Database.MigrateAsync();
    if (settings.GetValue<bool>("Uovt2022Curriculum"))
        await Uovt2022CurriculumSeeder.SeedAsync(db);
    if (settings.GetValue<bool>("SamplePlaceholders"))
        await local.SeedSamplePlaceholdersAsync(Path.GetFullPath(
            settings["ReferencePath"] ?? "../../../datasets/reference", app.Environment.ContentRootPath));
    if (settings.GetSection("Users").Get<SeedUser[]>() is { Length: > 0 } users)
        await local.SeedUsersAsync(users);
}
