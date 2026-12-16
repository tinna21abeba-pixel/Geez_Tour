using GeezTour.Api.DTOs.Media;
using GeezTour.Api.Models;

namespace GeezTour.Api.Services;

public interface IMediaService
{
    Task<IReadOnlyList<MediaItemDto>> GetByOwnerAsync(MediaOwnerType ownerType, Guid ownerId, CancellationToken cancellationToken);
    Task<ServiceResult<MediaItemDto>> UploadAsync(UploadMediaFormRequest request, Guid? uploadedBy, CancellationToken cancellationToken);
    Task<ServiceResult<MediaItemDto>> SetCoverAsync(Guid id, CancellationToken cancellationToken);
    Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken);
}
