using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SurveyApp.Application.Auth.DTOs;
using SurveyApp.Application.Auth.Interfaces;
using SurveyApp.Application.Common.Options;
using SurveyApp.Domain.Entities;

namespace SurveyApp.Infrastructure.Identity;

public sealed class RefreshTokenService : IRefreshTokenService
{
    private readonly ApplicationDbContext _db;
    private readonly JwtOptions _options;

    public RefreshTokenService(ApplicationDbContext db, IOptions<JwtOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<RefreshTokenInfo> IssueAsync(string userId, string? createdByIp, CancellationToken ct)
    {
        var plainToken = GeneratePlainToken();
        var entity = new RefreshToken
        {
            UserId = userId,
            TokenHash = HashToken(plainToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenExpirationDays),
            CreatedByIp = createdByIp
        };

        _db.RefreshTokens.Add(entity);
        await _db.SaveChangesAsync(ct);

        return new RefreshTokenInfo { Token = plainToken, ExpiresAtUtc = entity.ExpiresAt };
    }

    public async Task<RefreshTokenValidationResult> ValidateAndRotateAsync(
        string refreshToken,
        string? createdByIp,
        CancellationToken ct)
    {
        var existing = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == HashToken(refreshToken), ct);
        if (existing is null)
        {
            return Failed("Invalid refresh token.");
        }

        if (existing.IsRevoked)
        {
            // Possible token reuse - revoke the whole family for safety.
            await RevokeFamilyAsync(existing, "Token reuse detected.", createdByIp, ct);
            return Failed("Invalid refresh token.");
        }

        if (existing.IsExpired)
        {
            return Failed("Refresh token has expired. Please sign in again.");
        }

        var plainToken = GeneratePlainToken();
        var replacement = new RefreshToken
        {
            UserId = existing.UserId,
            TokenHash = HashToken(plainToken),
            ExpiresAt = DateTime.UtcNow.AddDays(_options.RefreshTokenExpirationDays),
            CreatedByIp = createdByIp
        };

        existing.RevokedAt = DateTime.UtcNow;
        existing.RevokedByIp = createdByIp;
        existing.ReasonRevoked = "Rotated";
        existing.ReplacedByTokenHash = replacement.TokenHash;

        _db.RefreshTokens.Add(replacement);
        await _db.SaveChangesAsync(ct);

        return new RefreshTokenValidationResult
        {
            Success = true,
            UserId = existing.UserId,
            NewToken = new RefreshTokenInfo { Token = plainToken, ExpiresAtUtc = replacement.ExpiresAt }
        };
    }

    public async Task RevokeAsync(string refreshToken, string? reason, CancellationToken ct)
    {
        var token = await _db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == HashToken(refreshToken), ct);
        if (token is null || !token.IsActive)
        {
            return;
        }

        token.RevokedAt = DateTime.UtcNow;
        token.ReasonRevoked = reason;
        await _db.SaveChangesAsync(ct);
    }

    public async Task RevokeAllForUserAsync(string userId, string? reason, CancellationToken ct)
    {
        var tokens = await _db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync(ct);

        var now = DateTime.UtcNow;
        foreach (var token in tokens)
        {
            token.RevokedAt = now;
            token.ReasonRevoked = reason;
        }

        await _db.SaveChangesAsync(ct);
    }

    private async Task RevokeFamilyAsync(RefreshToken token, string reason, string? ip, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        token.RevokedAt = now;
        token.ReasonRevoked = reason;
        token.RevokedByIp = ip;

        var descendants = await _db.RefreshTokens
            .Where(t => t.UserId == token.UserId && t.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var descendant in descendants)
        {
            descendant.RevokedAt = now;
            descendant.ReasonRevoked = reason;
            descendant.RevokedByIp = ip;
        }

        await _db.SaveChangesAsync(ct);
    }

    private static string GeneratePlainToken() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));

    private static string HashToken(string token)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(bytes);
    }

    private static RefreshTokenValidationResult Failed(string message) =>
        new() { Success = false, ErrorMessage = message };
}
