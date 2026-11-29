using System.Security.Claims;

namespace Project.Api.Services;

public interface IAccessDeniedAudit
{
    Task WriteAsync(ClaimsPrincipal user, CancellationToken cancellationToken);
}
