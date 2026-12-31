using System.Security.Claims;
using System.Text;
using AcademicRisk.Application.Auth;
using AcademicRisk.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace AcademicRisk.Infrastructure.Auth;

public class JwtOptions
{
    public string Key { get; set; } = "";
    public string Issuer { get; set; } = "academic-risk";
    public int HoursValid { get; set; } = 8;

    public static JwtOptions From(IConfiguration configuration)
    {
        var options = configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
        return options.Key.Length >= 32
            ? options
            : throw new InvalidOperationException("Setting Jwt:Key must have at least 32 characters. See docs/SETUP.md.");
    }

    public SymmetricSecurityKey CreateSecurityKey() => new(Encoding.UTF8.GetBytes(Key));
}

public class JwtTokenService(JwtOptions options) : ITokenService
{
    public LoginResult Create(AppUser user)
    {
        var expires = DateTime.UtcNow.AddHours(options.HoursValid);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer, Audience = options.Issuer, Expires = expires,
            Subject = new ClaimsIdentity([new Claim("name", user.UserName), new Claim("role", user.Role)]),
            SigningCredentials = new SigningCredentials(options.CreateSecurityKey(), SecurityAlgorithms.HmacSha256),
        });
        return new LoginResult(token, user.UserName, user.Role, expires);
    }
}

public class PasswordService : IPasswordService
{
    private readonly PasswordHasher<AppUser> _hasher = new();

    public string Hash(AppUser user, string password) => _hasher.HashPassword(user, password);

    public bool Verify(AppUser user, string password) =>
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
}
