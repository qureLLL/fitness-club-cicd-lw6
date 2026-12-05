using System.Security.Claims;
using LW4.FitnessClub.Models;

namespace LW4.FitnessClub.Services
{
    public interface ITokenService
    {
        (string Token, DateTime ExpiresAt) CreateAccessToken(User user);
        (string Token, DateTime ExpiresAt) CreateRefreshToken();
        string HashToken(string token);

        // Перевіряє підпис, issuer, audience — але не термін дії (для /refresh)
        Task<ClaimsIdentity> GetIdentityFromExpiredTokenAsync(string accessToken);
    }
}
