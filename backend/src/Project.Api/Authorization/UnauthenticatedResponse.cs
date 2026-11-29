using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Project.Api.Authorization;

// FR-008: the 401 body has the same type as the 403 and the login 401
public static class UnauthenticatedResponse
{
    public const string ErrorCode = "Unauthenticated";
    public const string Message = "Reikalingas prisijungimas";

    public static ValidationProblemDetails Details() => new(new Dictionary<string, string[]>
    {
        [""] = new[] { ErrorCode }
    })
    {
        Status = StatusCodes.Status401Unauthorized,
        Type = "https://tools.ietf.org/html/rfc9110#section-15.5.2",
        Title = Message,
        Detail = Message
    };

    public static Task WriteAsync(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status401Unauthorized;
        return response.WriteAsJsonAsync(Details(), options: null, contentType: "application/problem+json");
    }
}
