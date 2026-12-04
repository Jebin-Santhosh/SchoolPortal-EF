using Microsoft.EntityFrameworkCore;
using SchoolPortal.Api.Data;
using SchoolPortal.Api.Entities;

namespace SchoolPortal.Api.Repositories;

public class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly SchoolDbContext _db;

    public RefreshTokenRepository(SchoolDbContext db) => _db = db;

    public void Add(int userId, string tokenHash, DateTime expiresAt)
    {
        _db.RefreshTokens.Add(new RefreshToken { UserId = userId, TokenHash = tokenHash, ExpiresAt = expiresAt });
        _db.SaveChanges();
    }

    public RefreshToken? GetByHash(string tokenHash) =>
        _db.RefreshTokens.AsNoTracking().FirstOrDefault(r => r.TokenHash == tokenHash);

    public void Revoke(string tokenHash, string? replacedByHash) => _db.RefreshTokens
        .Where(r => r.TokenHash == tokenHash && r.RevokedAt == null)
        .ExecuteUpdate(s => s
            .SetProperty(r => r.RevokedAt, (DateTime?)DateTime.UtcNow)
            .SetProperty(r => r.ReplacedByHash, replacedByHash));

    public void RevokeAllForUser(int userId) => _db.RefreshTokens
        .Where(r => r.UserId == userId && r.RevokedAt == null)
        .ExecuteUpdate(s => s.SetProperty(r => r.RevokedAt, (DateTime?)DateTime.UtcNow));
}