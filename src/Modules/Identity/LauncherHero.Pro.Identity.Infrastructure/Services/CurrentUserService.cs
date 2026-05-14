using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LauncherHero.Pro.Shared.Security;
using Microsoft.AspNetCore.Http;

namespace LauncherHero.Pro.Identity.Infrastructure.Services;

internal sealed class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public Guid? UserId
    {
        get
        {
            var claim = Principal?.FindFirst(JwtRegisteredClaimNames.Sub);
            return claim is not null && Guid.TryParse(claim.Value, out var id) ? id : null;
        }
    }

    public Guid? SessionId
    {
        get
        {
            var claim = Principal?.FindFirst("session_id");
            return claim is not null && Guid.TryParse(claim.Value, out var id) ? id : null;
        }
    }

    public string? Email => Principal?.FindFirst(JwtRegisteredClaimNames.Email)?.Value;

    public string? Role => Principal?.FindFirst(ClaimTypes.Role)?.Value;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated ?? false;
}
