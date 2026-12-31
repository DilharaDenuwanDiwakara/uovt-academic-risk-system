using AcademicRisk.Application.Auth;
using AcademicRisk.Application.Common;
using AcademicRisk.Application.Data;
using AcademicRisk.Infrastructure.Auth;
using AcademicRisk.Infrastructure.Import;
using AcademicRisk.Infrastructure.MlService;
using AcademicRisk.Infrastructure.Persistence;
using AcademicRisk.Infrastructure.Persistence.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AcademicRisk.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var cs = configuration.GetConnectionString("AcademicRisk")
                ?? throw new InvalidOperationException("Missing AcademicRisk connection string. See docs/SETUP.md.");
            var mlUrl = configuration["MlService:Url"]
                ?? throw new InvalidOperationException("Missing MlService:Url setting. See docs/SETUP.md.");

            services.AddDbContext<AcademicRiskDbContext>(options =>
                options.UseNpgsql(cs)
                .UseSnakeCaseNamingConvention());
            services.AddScoped<IAppDbContext>(p => p.GetRequiredService<AcademicRiskDbContext>());
            services.AddScoped<LocalDataSeeder>();

            services.AddSingleton<IResultFileReader, CsvResultFileReader>();
            services.AddSingleton(JwtOptions.From(configuration));
            services.AddSingleton<ITokenService, JwtTokenService>();
            services.AddSingleton<IPasswordService, PasswordService>();
            services.AddHttpClient<IMlServiceClient, MlServiceClient>(c =>
            {
                c.BaseAddress = new Uri(mlUrl);
                c.Timeout = TimeSpan.FromSeconds(60);
            });

            return services;
        }
    }
}
