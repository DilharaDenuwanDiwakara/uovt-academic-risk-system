using AcademicRisk.Application.Auth;
using AcademicRisk.Application.Data;
using AcademicRisk.Application.Explanations;
using AcademicRisk.Application.Predictions;
using AcademicRisk.Application.Recommendations;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicRisk.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services) => services
        .AddScoped<AuthService>()
        .AddScoped<ResultImportService>()
        .AddScoped<PredictionService>()
        .AddScoped<ExplanationService>()
        .AddScoped<InterventionService>()
        .AddSingleton<IRecommendationEngine, StarterRecommendationEngine>();
}
