using SchoolPortal.Api.Dtos;

namespace SchoolPortal.Api.Services;

public interface IAuthService
{
    int Register(RegisterRequest r);
    AuthTokens? Login(LoginRequest r);
    AuthTokens? Refresh(string? refreshToken);
    void Logout(string? refreshToken);
    bool EnsureAdmin(string? email, string? password);
}