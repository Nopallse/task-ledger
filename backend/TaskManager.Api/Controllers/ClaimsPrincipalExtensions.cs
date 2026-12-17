using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using TaskManager.Api.Application.Exceptions;

namespace TaskManager.Api.Controllers;

internal static class ClaimsPrincipalExtensions
{
    public static long GetUserId(this ClaimsPrincipal principal)
    {
        var raw = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        if (long.TryParse(raw, out var userId))
        {
            return userId;
        }

        throw new UnauthorizedException("Invalid authentication token.", "INVALID_TOKEN");
    }
}
