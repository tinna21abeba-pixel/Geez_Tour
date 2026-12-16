using GeezTour.Api.Models;

namespace GeezTour.Api.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(AppUser user, IList<string> roles);
    string GenerateRefreshToken();
    string HashToken(string token);
}
