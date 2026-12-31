using AcademicRisk.Application.Common;

namespace AcademicRisk.Api;

public class CurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public string UserName => accessor.HttpContext?.User.Identity?.Name ?? "system";
}
