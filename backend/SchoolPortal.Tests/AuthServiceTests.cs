using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Moq;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Entities;
using SchoolPortal.Api.Repositories;
using SchoolPortal.Api.Services;

namespace SchoolPortal.Tests;

public class AuthServiceTests
{
    private readonly Mock<IUserRepository> _repo = new();
    private readonly Mock<IRefreshTokenRepository> _tokens = new();
    private readonly AuthService _svc;

    public AuthServiceTests() => _svc = new AuthService(_repo.Object, _tokens.Object, Cfg());

    private static IConfiguration Cfg() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "Test-Signing-Key-That-Is-At-Least-32-Chars!",
            ["Jwt:Issuer"] = "test",
            ["Jwt:Audience"] = "test",
            ["Jwt:AccessMinutes"] = "15",
            ["Jwt:RefreshDays"] = "7"
        })
        .Build();

    private static string Hash(string t) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(t)));

    private static RegisterRequest Reg() => new()
    {
        FullName = "Anitha",
        DateOfBirth = new DateTime(1988, 5, 10),
        Designation = "Teacher",
        Email = "Anitha@School.com",
        Password = "teach123"
    };

    private static User Stored() => new()
    {
        UserId = 1,
        FullName = "Anitha",
        Designation = "Teacher",
        Email = "anitha@school.com",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("teach123"),
        Status = "Approved"
    };

    private static RefreshToken Valid(string raw) => new()
    {
        UserId = 1,
        TokenHash = Hash(raw),
        ExpiresAt = DateTime.UtcNow.AddDays(1)
    };

    [Fact]
    public void Register_StoresBcryptHash_NeverThePlainPassword()
    {
        User? saved = null;
        _repo.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(1);

        _svc.Register(Reg());

        Assert.NotEqual("teach123", saved!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("teach123", saved.PasswordHash));
        Assert.Equal("anitha@school.com", saved.Email);
    }

    [Fact]
    public void Register_DuplicateEmail_Throws_AndDoesNotInsert()
    {
        _repo.Setup(x => x.GetByEmail("anitha@school.com")).Returns(Stored());

        Assert.Throws<InvalidOperationException>(() => _svc.Register(Reg()));
        _repo.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public void Register_Teacher_IsPending()
    {
        User? saved = null;
        _repo.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(1);

        _svc.Register(Reg());

        Assert.Equal("Pending", saved!.Status);
    }

    [Fact]
    public void Register_Student_IsApprovedImmediately()
    {
        User? saved = null;
        _repo.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(1);
        var req = Reg();
        req.Designation = "Student";

        _svc.Register(req);

        Assert.Equal("Approved", saved!.Status);
    }

    [Fact]
    public void Login_WrongPassword_ReturnsNull_AndIssuesNoToken()
    {
        _repo.Setup(x => x.GetByEmail("anitha@school.com")).Returns(Stored());

        Assert.Null(_svc.Login(new LoginRequest { Email = "anitha@school.com", Password = "wrong" }));
        _tokens.Verify(x => x.Add(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public void Login_PendingTeacher_IsBlockedWithApprovalMessage()
    {
        var u = Stored();
        u.Status = "Pending";
        _repo.Setup(x => x.GetByEmail("anitha@school.com")).Returns(u);

        var ex = Assert.Throws<UnauthorizedAccessException>(() => _svc.Login(new LoginRequest { Email = "anitha@school.com", Password = "teach123" }));
        Assert.Contains("awaiting admin approval", ex.Message);
    }

    [Fact]
    public void Login_CorrectPassword_IssuesJwt_AndStoresOnlyTheRefreshTokenHash()
    {
        _repo.Setup(x => x.GetByEmail("anitha@school.com")).Returns(Stored());
        string? stored = null;
        _tokens.Setup(x => x.Add(1, It.IsAny<string>(), It.IsAny<DateTime>())).Callback<int, string, DateTime>((_, h, _) => stored = h);

        var t = _svc.Login(new LoginRequest { Email = "anitha@school.com", Password = "teach123" });

        Assert.NotNull(t);
        Assert.Equal("Teacher", t!.User.Designation);
        Assert.Equal(3, t.AccessToken.Split('.').Length);
        Assert.Equal(128, t.RefreshToken.Length);
        Assert.Equal(Hash(t.RefreshToken), stored);
        Assert.NotEqual(t.RefreshToken, stored);
        Assert.True(t.AccessExpiresAt <= DateTime.UtcNow.AddMinutes(15));
    }

    [Fact]
    public void Refresh_ValidToken_RotatesAndRevokesTheOldOne()
    {
        const string old = "old-refresh-token";
        _tokens.Setup(x => x.GetByHash(Hash(old))).Returns(Valid(old));
        _repo.Setup(x => x.GetById(1)).Returns(Stored());

        var t = _svc.Refresh(old);

        Assert.NotNull(t);
        Assert.NotEqual(old, t!.RefreshToken);
        _tokens.Verify(x => x.Add(1, Hash(t.RefreshToken), It.IsAny<DateTime>()), Times.Once);
        _tokens.Verify(x => x.Revoke(Hash(old), Hash(t.RefreshToken)), Times.Once);
    }

    [Fact]
    public void Refresh_ReusedRevokedToken_RevokesEverySessionForThatUser()
    {
        const string stolen = "already-used-token";
        var rt = Valid(stolen);
        rt.RevokedAt = DateTime.UtcNow.AddMinutes(-5);
        _tokens.Setup(x => x.GetByHash(Hash(stolen))).Returns(rt);

        Assert.Null(_svc.Refresh(stolen));
        _tokens.Verify(x => x.RevokeAllForUser(1), Times.Once);
        _tokens.Verify(x => x.Add(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public void Refresh_ExpiredToken_ReturnsNull()
    {
        const string raw = "expired-token";
        var rt = Valid(raw);
        rt.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        _tokens.Setup(x => x.GetByHash(Hash(raw))).Returns(rt);

        Assert.Null(_svc.Refresh(raw));
        _tokens.Verify(x => x.Add(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<DateTime>()), Times.Never);
    }

    [Fact]
    public void Refresh_UserNoLongerApproved_FailsAndRevokesToken()
    {
        const string raw = "valid-token";
        _tokens.Setup(x => x.GetByHash(Hash(raw))).Returns(Valid(raw));
        var u = Stored();
        u.Status = "Rejected";
        _repo.Setup(x => x.GetById(1)).Returns(u);

        Assert.Null(_svc.Refresh(raw));
        _tokens.Verify(x => x.Revoke(Hash(raw), null), Times.Once);
    }

    [Fact]
    public void Refresh_UnknownToken_ReturnsNull()
    {
        _tokens.Setup(x => x.GetByHash(It.IsAny<string>())).Returns((RefreshToken?)null);

        Assert.Null(_svc.Refresh("never-issued"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Refresh_NoCookie_ReturnsNull_WithoutQueryingDatabase(string? raw)
    {
        Assert.Null(_svc.Refresh(raw));
        _tokens.Verify(x => x.GetByHash(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void Logout_RevokesTheRefreshToken()
    {
        _svc.Logout("my-token");

        _tokens.Verify(x => x.Revoke(Hash("my-token"), null), Times.Once);
    }

    [Fact]
    public void EnsureAdmin_NoAdminYet_CreatesApprovedAdmin()
    {
        _repo.Setup(x => x.AdminExists()).Returns(false);
        User? saved = null;
        _repo.Setup(x => x.Add(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(1);

        Assert.True(_svc.EnsureAdmin("Admin@School.com", "Str0ng-Admin-Pass"));
        Assert.Equal("Admin", saved!.Designation);
        Assert.Equal("Approved", saved.Status);
        Assert.Equal("admin@school.com", saved.Email);
    }

    [Fact]
    public void EnsureAdmin_AdminAlreadyExists_DoesNothing()
    {
        _repo.Setup(x => x.AdminExists()).Returns(true);

        Assert.False(_svc.EnsureAdmin("a@b.com", "whatever-password"));
        _repo.Verify(x => x.Add(It.IsAny<User>()), Times.Never);
    }
}