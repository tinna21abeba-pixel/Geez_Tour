using GeezTour.Api.DTOs.Favorites;

namespace GeezTour.Api.Services;

public interface IFavoriteService
{
    Task<ServiceResult<IReadOnlyList<FavoriteItemDto>>> GetMyFavoritesAsync(
        Guid userId,
        string? type,
        CancellationToken cancellationToken);

    Task<ServiceResult<FavoriteItemDto>> AddFavoriteAsync(
        Guid userId,
        string type,
        Guid targetId,
        CancellationToken cancellationToken);

    Task<ServiceResult<bool>> RemoveFavoriteAsync(
        Guid userId,
        string type,
        Guid targetId,
        CancellationToken cancellationToken);
}
