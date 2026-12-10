using System.Security.Claims;
using ClaimsManagement.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace ClaimsManagement.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController(IAuthService auth) : ControllerBase
{
    [HttpPost("login"), AllowAnonymous, EnableRateLimiting("login")]
    public Task<LoginResponse> Login(LoginRequest request, CancellationToken ct) => auth.Login(request, ct);
    [HttpGet("me"), Authorize]
    public Task<UserDto> Me(CancellationToken ct) => auth.Me(Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!), ct);
}
