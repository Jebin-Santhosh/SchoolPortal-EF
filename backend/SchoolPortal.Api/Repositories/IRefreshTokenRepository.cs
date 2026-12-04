using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Repositories;

public interface IRefreshTokenRepository
{
    void Add(int userId, string tokenHash, DateTime expiresAt);
    RefreshToken? GetByHash(string tokenHash);
    void Revoke(string tokenHash, string? replacedByHash);
    void RevokeAllForUser(int userId);
}