using AcademicRisk.Application.Common;
using AcademicRisk.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AcademicRisk.Application.Auth;

public record LoginResult(string Token, string UserName, string Role, DateTime ExpiresAt);

public interface IPasswordService
{
    string Hash(AppUser user, string password);
    bool Verify(AppUser user, string password);
}

public interface ITokenService
{
    LoginResult Create(AppUser user);
}

public class AuthService(IAppDbContext db, IPasswordService passwords, ITokenService tokens)
{
    /// <summary>Returns null when the name or password is wrong.</summary>
    public async Task<LoginResult?> LoginAsync(string userName, string password, CancellationToken ct)
    {
        var user = await db.AppUsers.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName, ct);
        return user is not null && passwords.Verify(user, password) ? tokens.Create(user) : null;
    }
}
