using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Auth;
using GeezTour.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly RoleManager<IdentityRole<Guid>> _roleManager;
    private readonly AppDbContext _dbContext;
    private readonly ITokenService _tokenService;
    private readonly IConfiguration _configuration;

    public AuthService(
        UserManager<AppUser> userManager,
        RoleManager<IdentityRole<Guid>> roleManager,
        AppDbContext dbContext,
        ITokenService tokenService,
        IConfiguration configuration)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _dbContext = dbContext;
        _tokenService = tokenService;
        _configuration = configuration;
    }

    public async Task<AuthOperationResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedEmail = request.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status409Conflict,
                "An account with this email already exists.");
        }

        var user = new AppUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            FullName = request.FullName.Trim(),
            EmailConfirmed = true
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            var message = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return AuthOperationResult.Failure(StatusCodes.Status400BadRequest, message);
        }

        if (!await _roleManager.RoleExistsAsync(AppRoles.Visitor))
        {
            await _roleManager.CreateAsync(new IdentityRole<Guid>(AppRoles.Visitor));
        }

        await _userManager.AddToRoleAsync(user, AppRoles.Visitor);
        var roles = await _userManager.GetRolesAsync(user);
        var authResponse = await IssueTokensAsync(user, roles, cancellationToken);

        return AuthOperationResult.Success(StatusCodes.Status201Created, authResponse);
    }

    public async Task<AuthOperationResult> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(request.Email.Trim());
        if (user is null || user.IsDeleted)
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.");
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status401Unauthorized,
                "Invalid email or password.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        var authResponse = await IssueTokensAsync(user, roles, cancellationToken);

        return AuthOperationResult.Success(StatusCodes.Status200OK, authResponse);
    }

    public async Task<AuthOperationResult> RefreshAsync(
        string refreshToken,
        CancellationToken cancellationToken)
    {
        var tokenHash = _tokenService.HashToken(refreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is null || !storedToken.IsActive || storedToken.User.IsDeleted)
        {
            return AuthOperationResult.Failure(
                StatusCodes.Status401Unauthorized,
                "Invalid or expired refresh token.");
        }

        var rawNewRefreshToken = _tokenService.GenerateRefreshToken();
        var newRefreshTokenHash = _tokenService.HashToken(rawNewRefreshToken);

        storedToken.RevokedAt = DateTime.UtcNow;
        storedToken.ReplacedByTokenHash = newRefreshTokenHash;

        var refreshDays = _configuration.GetValue("Jwt:RefreshTokenDays", 7);
        var replacement = new RefreshToken
        {
            UserId = storedToken.UserId,
            TokenHash = newRefreshTokenHash,
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays)
        };

        _dbContext.RefreshTokens.Add(replacement);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var roles = await _userManager.GetRolesAsync(storedToken.User);
        var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(storedToken.User, roles);

        return AuthOperationResult.Success(
            StatusCodes.Status200OK,
            BuildAuthResponse(storedToken.User, roles, accessToken, rawNewRefreshToken, expiresAt));
    }

    public async Task LogoutAsync(string refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
        {
            return;
        }

        var tokenHash = _tokenService.HashToken(refreshToken);
        var storedToken = await _dbContext.RefreshTokens
            .FirstOrDefaultAsync(rt => rt.TokenHash == tokenHash, cancellationToken);

        if (storedToken is not null && storedToken.RevokedAt is null)
        {
            storedToken.RevokedAt = DateTime.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(
        AppUser user,
        IList<string> roles,
        CancellationToken cancellationToken)
    {
        var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(user, roles);
        var rawRefreshToken = _tokenService.GenerateRefreshToken();
        var refreshDays = _configuration.GetValue("Jwt:RefreshTokenDays", 7);

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = _tokenService.HashToken(rawRefreshToken),
            ExpiresAt = DateTime.UtcNow.AddDays(refreshDays)
        };

        _dbContext.RefreshTokens.Add(refreshTokenEntity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return BuildAuthResponse(user, roles, accessToken, rawRefreshToken, expiresAt);
    }

    private static AuthResponse BuildAuthResponse(
        AppUser user,
        IList<string> roles,
        string accessToken,
        string refreshToken,
        DateTime expiresAt)
    {
        var userSummary = new UserSummaryDto(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.PreferredLanguage,
            roles.ToList());

        return new AuthResponse(accessToken, refreshToken, expiresAt, userSummary);
    }
}
