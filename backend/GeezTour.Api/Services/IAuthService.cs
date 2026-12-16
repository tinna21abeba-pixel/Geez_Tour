using GeezTour.Api.DTOs.Auth;

namespace GeezTour.Api.Services;

public record AuthOperationResult(
    bool Succeeded,
    int StatusCode,
    string? ErrorMessage,
    AuthResponse? Data)
{
    public static AuthOperationResult Success(int statusCode, AuthResponse data) =>
        new(true, statusCode, null, data);

    public static AuthOperationResult Failure(int statusCode, string errorMessage) =>
        new(false, statusCode, errorMessage, null);
}

public interface IAuthService
{
    Task<AuthOperationResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<AuthOperationResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<AuthOperationResult> RefreshAsync(string refreshToken, CancellationToken cancellationToken);
    Task LogoutAsync(string refreshToken, CancellationToken cancellationToken);
}
