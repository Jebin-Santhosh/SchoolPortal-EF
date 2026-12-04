using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    public const string RefreshCookie = "refresh_token";

    private readonly IAuthService _auth;

    public AuthController(IAuthService auth) => _auth = auth;

    [HttpPost("register")]
    public IActionResult Register(RegisterRequest req)
    {
        try
        {
            var id = _auth.Register(req);
            var msg = req.Designation == "Teacher"
                ? "Registered. An admin must approve your teacher account before you can sign in."
                : "Registered successfully";
            return Ok(new { userId = id, message = msg });
        }
        catch (ArgumentException e) { return BadRequest(e.Message); }
        catch (InvalidOperationException e) { return Conflict(e.Message); }
    }

    [HttpPost("login")]
    public IActionResult Login(LoginRequest req)
    {
        try
        {
            var t = _auth.Login(req);
            if (t == null) return Unauthorized("Invalid email or password");
            SetRefreshCookie(t);
            return Ok(ToResponse(t));
        }
        catch (UnauthorizedAccessException e) { return StatusCode(StatusCodes.Status403Forbidden, e.Message); }
    }

    [HttpPost("refresh")]
    public IActionResult Refresh()
    {
        var t = _auth.Refresh(Request.Cookies[RefreshCookie]);
        if (t == null)
        {
            ClearRefreshCookie();
            return Unauthorized("Session expired");
        }
        SetRefreshCookie(t);
        return Ok(ToResponse(t));
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        _auth.Logout(Request.Cookies[RefreshCookie]);
        ClearRefreshCookie();
        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public IActionResult Me() => Ok(new AuthResponse
    {
        UserId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!),
        FullName = User.FindFirstValue(ClaimTypes.Name)!,
        Designation = User.FindFirstValue(ClaimTypes.Role)!
    });

    private static TokenResponse ToResponse(AuthTokens t) => new()
    {
        AccessToken = t.AccessToken,
        ExpiresAt = t.AccessExpiresAt,
        User = t.User
    };

    private void SetRefreshCookie(AuthTokens t) =>
        Response.Cookies.Append(RefreshCookie, t.RefreshToken, Options(t.RefreshExpiresAt));

    private void ClearRefreshCookie() =>
        Response.Cookies.Delete(RefreshCookie, Options(null));

    private static CookieOptions Options(DateTime? expires) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth",
        Expires = expires
    };
}