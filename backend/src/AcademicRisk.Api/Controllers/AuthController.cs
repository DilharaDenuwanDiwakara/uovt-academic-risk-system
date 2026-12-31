using AcademicRisk.Application.Auth;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcademicRisk.Api.Controllers;

public record LoginRequest(string UserName, string Password);

[ApiController, Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous]
    public async Task<ActionResult<LoginResult>> Login(LoginRequest request, CancellationToken ct) =>
        await auth.LoginAsync(request.UserName, request.Password, ct) is { } result
            ? result
            : Problem(statusCode: 401, title: "Wrong user name or password.");
}
