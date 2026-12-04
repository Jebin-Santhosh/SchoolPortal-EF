using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SchoolPortal.Api.Controllers;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Tests;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _svc = new();

    private AuthController Make(string? cookie = null)
    {
        var ctx = new DefaultHttpContext();
        if (cookie != null) ctx.Request.Headers["Cookie"] = cookie;
        return new AuthController(_svc.Object) { ControllerContext = new ControllerContext { HttpContext = ctx } };
    }

    private static AuthTokens Tokens() => new()
    {
        User = new AuthResponse { UserId = 1, FullName = "Anitha", Designation = "Teacher" },
        AccessToken = "acc",
        AccessExpiresAt = DateTime.UtcNow.AddMinutes(15),
        RefreshToken = "ref",
        RefreshExpiresAt = DateTime.UtcNow.AddDays(7)
    };

    [Fact]
    public void Login_ReturnsAccessTokenInBody_AndOnlyTheRefreshTokenAsCookie()
    {
        _svc.Setup(x => x.Login(It.IsAny<LoginRequest>())).Returns(Tokens());
        var c = Make();

        var res = c.Login(new LoginRequest { Email = "a@b.com", Password = "x" });

        var body = Assert.IsType<TokenResponse>(Assert.IsType<OkObjectResult>(res).Value);
        Assert.Equal("acc", body.AccessToken);
        Assert.Equal("Teacher", body.User.Designation);
        var sc = c.Response.Headers["Set-Cookie"].ToArray();
        var cookie = Assert.Single(sc)!;
        Assert.StartsWith("refresh_token=ref", cookie);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TokenResponse_HasNoRefreshTokenProperty()
    {
        Assert.Null(typeof(TokenResponse).GetProperty("RefreshToken"));
    }

    [Fact]
    public void Login_PendingTeacher_Returns403()
    {
        _svc.Setup(x => x.Login(It.IsAny<LoginRequest>())).Throws(new UnauthorizedAccessException("awaiting admin approval"));

        var res = Assert.IsType<ObjectResult>(Make().Login(new LoginRequest()));

        Assert.Equal(403, res.StatusCode);
    }

    [Fact]
    public void Refresh_ValidCookie_ReturnsNewAccessToken_AndRotatesCookie()
    {
        _svc.Setup(x => x.Refresh("old")).Returns(Tokens());
        var c = Make("refresh_token=old");

        var body = Assert.IsType<TokenResponse>(Assert.IsType<OkObjectResult>(c.Refresh()).Value);

        Assert.Equal("acc", body.AccessToken);
        Assert.StartsWith("refresh_token=ref", Assert.Single(c.Response.Headers["Set-Cookie"].ToArray())!);
    }

    [Fact]
    public void Refresh_InvalidToken_Returns401_AndClearsCookie()
    {
        _svc.Setup(x => x.Refresh(It.IsAny<string?>())).Returns((AuthTokens?)null);
        var c = Make("refresh_token=bad");

        Assert.IsType<UnauthorizedObjectResult>(c.Refresh());
        Assert.StartsWith("refresh_token=;", Assert.Single(c.Response.Headers["Set-Cookie"].ToArray())!);
    }

    [Fact]
    public void Logout_RevokesTheCookieToken_AndReturns204()
    {
        var c = Make("refresh_token=abc");

        Assert.IsType<NoContentResult>(c.Logout());
        _svc.Verify(x => x.Logout("abc"), Times.Once);
    }
}