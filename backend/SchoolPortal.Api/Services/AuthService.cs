using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using SchoolPortal.Api.Dtos;
using SchoolPortal.Api.Entities;
using SchoolPortal.Api.Repositories;

namespace SchoolPortal.Api.Services;

public class AuthService : IAuthService
{
    private readonly IUserRepository _repo;
    private readonly IRefreshTokenRepository _tokens;
    private readonly IConfiguration _cfg;

    public AuthService(IUserRepository repo, IRefreshTokenRepository tokens, IConfiguration cfg)
    {
        _repo = repo;
        _tokens = tokens;
        _cfg = cfg;
    }

    public int Register(RegisterRequest r)
    {
        Validate(r);
        var em = r.Email.Trim().ToLower();
        if (_repo.GetByEmail(em) != null) throw new InvalidOperationException("Email is already registered");
        return _repo.Add(new User
        {
            FullName = r.FullName.Trim(),
            DateOfBirth = r.DateOfBirth,
            Designation = r.Designation,
            Email = em,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(r.Password),
            Status = r.Designation == "Teacher" ? "Pending" : "Approved"
        });
    }

    public AuthTokens? Login(LoginRequest r)
    {
        if (r == null || string.IsNullOrWhiteSpace(r.Email) || string.IsNullOrWhiteSpace(r.Password)) return null;
        var u = _repo.GetByEmail(r.Email.Trim().ToLower());
        if (u == null || !BCrypt.Net.BCrypt.Verify(r.Password, u.PasswordHash)) return null;
        if (u.Status == "Pending") throw new UnauthorizedAccessException("Your teacher account is awaiting admin approval");
        if (u.Status != "Approved") throw new UnauthorizedAccessException("Your teacher account registration was rejected");
        return Issue(u);
    }

    public AuthTokens? Refresh(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken)) return null;
        var h = Hash(refreshToken);
        var rt = _tokens.GetByHash(h);
        if (rt == null) return null;
        if (rt.RevokedAt != null)
        {
            _tokens.RevokeAllForUser(rt.UserId);
            return null;
        }
        if (rt.ExpiresAt <= DateTime.UtcNow) return null;
        var u = _repo.GetById(rt.UserId);
        if (u == null || u.Status != "Approved")
        {
            _tokens.Revoke(h, null);
            return null;
        }
        var t = Issue(u);
        _tokens.Revoke(h, Hash(t.RefreshToken));
        return t;
    }

    public void Logout(string? refreshToken)
    {
        if (!string.IsNullOrWhiteSpace(refreshToken)) _tokens.Revoke(Hash(refreshToken), null);
    }

    public bool EnsureAdmin(string? email, string? password)
    {
        if (_repo.AdminExists()) return false;
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("No admin account exists. Set Admin:Email and Admin:Password (min 12 characters) with 'dotnet user-secrets'.");
        _repo.Add(new User
        {
            FullName = "System Administrator",
            DateOfBirth = new DateTime(1990, 1, 1),
            Designation = "Admin",
            Email = email.Trim().ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Status = "Approved"
        });
        return true;
    }

    private AuthTokens Issue(User u)
    {
        var accessExp = DateTime.UtcNow.AddMinutes(int.Parse(_cfg["Jwt:AccessMinutes"]!));
        var refresh = Convert.ToHexString(RandomNumberGenerator.GetBytes(64));
        var refreshExp = DateTime.UtcNow.AddDays(int.Parse(_cfg["Jwt:RefreshDays"]!));
        _tokens.Add(u.UserId, Hash(refresh), refreshExp);
        return new AuthTokens
        {
            User = new AuthResponse { UserId = u.UserId, FullName = u.FullName, Designation = u.Designation },
            AccessToken = CreateToken(u, accessExp),
            AccessExpiresAt = accessExp,
            RefreshToken = refresh,
            RefreshExpiresAt = refreshExp
        };
    }

    private string CreateToken(User u, DateTime exp)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_cfg["Jwt:Key"]!));
        var desc = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, u.UserId.ToString()),
                new Claim(ClaimTypes.Name, u.FullName),
                new Claim(ClaimTypes.Email, u.Email),
                new Claim(ClaimTypes.Role, u.Designation)
            }),
            Issuer = _cfg["Jwt:Issuer"],
            Audience = _cfg["Jwt:Audience"],
            Expires = exp,
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
        };
        return new JsonWebTokenHandler().CreateToken(desc);
    }

    private static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static void Validate(RegisterRequest? r)
    {
        if (r == null) throw new ArgumentException("Request body is required");
        if (string.IsNullOrWhiteSpace(r.FullName)) throw new ArgumentException("Name is required");
        if (string.IsNullOrWhiteSpace(r.Email) || !r.Email.Contains('@')) throw new ArgumentException("A valid email is required");
        if (string.IsNullOrEmpty(r.Password) || r.Password.Length < 6) throw new ArgumentException("Password must be at least 6 characters");
        if (r.Designation != "Teacher" && r.Designation != "Student") throw new ArgumentException("Designation must be Teacher or Student");
        if (r.DateOfBirth >= DateTime.Today) throw new ArgumentException("Date of birth must be in the past");
    }
}