using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using GeezTour.Api.Data;
using GeezTour.Api.DTOs.Media;
using GeezTour.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GeezTour.Api.Services;

public class MediaService : IMediaService
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly AppDbContext _dbContext;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public MediaService(
        AppDbContext dbContext,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        _dbContext = dbContext;
        _configuration = configuration;
        _environment = environment;
    }

    public async Task<IReadOnlyList<MediaItemDto>> GetByOwnerAsync(
        MediaOwnerType ownerType,
        Guid ownerId,
        CancellationToken cancellationToken)
    {
        return await _dbContext.Media
            .AsNoTracking()
            .Where(m => m.OwnerType == ownerType && m.OwnerId == ownerId)
            .OrderByDescending(m => m.IsCover)
            .ThenBy(m => m.SortOrder)
            .ThenBy(m => m.CreatedAt)
            .Select(m => MapItem(m))
            .ToListAsync(cancellationToken);
    }

    public async Task<ServiceResult<MediaItemDto>> UploadAsync(
        UploadMediaFormRequest request,
        Guid? uploadedBy,
        CancellationToken cancellationToken)
    {
        var validationError = await ValidateImageAsync(request.File, cancellationToken);
        if (validationError is not null)
        {
            return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status400BadRequest, validationError);
        }

        if (request.OwnerType == MediaOwnerType.Destination)
        {
            var exists = await _dbContext.Destinations.AnyAsync(d => d.Id == request.OwnerId, cancellationToken);
            if (!exists)
            {
                return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status404NotFound, "Destination not found.");
            }
        }
        else if (request.OwnerType == MediaOwnerType.Accommodation)
        {
            var exists = await _dbContext.Accommodations.AnyAsync(a => a.Id == request.OwnerId, cancellationToken);
            if (!exists)
            {
                return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status404NotFound, "Accommodation not found.");
            }
        }
        else if (request.OwnerType == MediaOwnerType.Food)
        {
            var exists = await _dbContext.Foods.AnyAsync(f => f.Id == request.OwnerId, cancellationToken);
            if (!exists)
            {
                return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status404NotFound, "Food not found.");
            }
        }
        else if (request.OwnerType == MediaOwnerType.Restaurant)
        {
            var exists = await _dbContext.Restaurants.AnyAsync(r => r.Id == request.OwnerId, cancellationToken);
            if (!exists)
            {
                return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status404NotFound, "Restaurant not found.");
            }
        }

        var (url, publicId, uploadError) = await StoreImageAsync(request.File, request.OwnerType, cancellationToken);
        if (uploadError is not null)
        {
            return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status502BadGateway, uploadError);
        }

        var existingMedia = await _dbContext.Media
            .Where(m => m.OwnerType == request.OwnerType && m.OwnerId == request.OwnerId)
            .ToListAsync(cancellationToken);

        var makeCover = request.IsCover || existingMedia.Count == 0;
        if (makeCover)
        {
            foreach (var item in existingMedia)
            {
                item.IsCover = false;
            }
        }

        var media = new Media
        {
            OwnerType = request.OwnerType,
            OwnerId = request.OwnerId,
            Url = url!,
            PublicId = publicId,
            AltText = string.IsNullOrWhiteSpace(request.AltText)
                ? Path.GetFileNameWithoutExtension(request.File.FileName)
                : request.AltText.Trim(),
            SortOrder = request.SortOrder > 0 ? request.SortOrder : existingMedia.Count,
            IsCover = makeCover,
            UploadedBy = uploadedBy
        };

        _dbContext.Media.Add(media);
        await SyncDestinationCoverAsync(request.OwnerType, request.OwnerId, media, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<MediaItemDto>.Success(StatusCodes.Status201Created, MapItem(media));
    }

    public async Task<ServiceResult<MediaItemDto>> SetCoverAsync(Guid id, CancellationToken cancellationToken)
    {
        var media = await _dbContext.Media.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (media is null)
        {
            return ServiceResult<MediaItemDto>.Failure(StatusCodes.Status404NotFound, "Media item not found.");
        }

        var siblings = await _dbContext.Media
            .Where(m => m.OwnerType == media.OwnerType && m.OwnerId == media.OwnerId)
            .ToListAsync(cancellationToken);

        foreach (var item in siblings)
        {
            item.IsCover = item.Id == media.Id;
        }

        await SyncDestinationCoverAsync(media.OwnerType, media.OwnerId, media, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return ServiceResult<MediaItemDto>.Success(StatusCodes.Status200OK, MapItem(media));
    }

    public async Task<ServiceResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        var media = await _dbContext.Media.FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
        if (media is null)
        {
            return ServiceResult<bool>.Failure(StatusCodes.Status404NotFound, "Media item not found.");
        }

        await DeleteStoredFileAsync(media);

        var ownerType = media.OwnerType;
        var ownerId = media.OwnerId;
        var wasCover = media.IsCover;

        _dbContext.Media.Remove(media);
        await _dbContext.SaveChangesAsync(cancellationToken);

        if (wasCover)
        {
            var nextCover = await _dbContext.Media
                .Where(m => m.OwnerType == ownerType && m.OwnerId == ownerId)
                .OrderBy(m => m.SortOrder)
                .ThenBy(m => m.CreatedAt)
                .FirstOrDefaultAsync(cancellationToken);

            if (nextCover is not null)
            {
                nextCover.IsCover = true;
            }

            await SyncDestinationCoverAsync(ownerType, ownerId, nextCover, cancellationToken);
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult<bool>.Success(StatusCodes.Status204NoContent, true);
    }

    private async Task SyncDestinationCoverAsync(
        MediaOwnerType ownerType,
        Guid ownerId,
        Media? coverMedia,
        CancellationToken cancellationToken)
    {
        if (ownerType == MediaOwnerType.Destination)
        {
            var destination = await _dbContext.Destinations.FirstOrDefaultAsync(d => d.Id == ownerId, cancellationToken);
            if (destination is null)
            {
                return;
            }

            if (coverMedia is null)
            {
                destination.CoverImageUrl = null;
                destination.CoverImageAlt = null;
            }
            else if (coverMedia.IsCover)
            {
                destination.CoverImageUrl = coverMedia.Url;
                destination.CoverImageAlt = coverMedia.AltText ?? destination.Name;
            }
            return;
        }

        if (ownerType == MediaOwnerType.Accommodation)
        {
            var accommodation = await _dbContext.Accommodations.FirstOrDefaultAsync(a => a.Id == ownerId, cancellationToken);
            if (accommodation is null)
            {
                return;
            }

            if (coverMedia is null)
            {
                accommodation.CoverImageUrl = null;
                accommodation.CoverImageAlt = null;
            }
            else if (coverMedia.IsCover)
            {
                accommodation.CoverImageUrl = coverMedia.Url;
                accommodation.CoverImageAlt = coverMedia.AltText ?? accommodation.Name;
            }
            return;
        }

        if (ownerType == MediaOwnerType.Food)
        {
            var food = await _dbContext.Foods.FirstOrDefaultAsync(f => f.Id == ownerId, cancellationToken);
            if (food is null)
            {
                return;
            }

            if (coverMedia is null)
            {
                food.CoverImageUrl = null;
                food.CoverImageAlt = null;
            }
            else if (coverMedia.IsCover)
            {
                food.CoverImageUrl = coverMedia.Url;
                food.CoverImageAlt = coverMedia.AltText ?? food.Name;
            }
            return;
        }

        if (ownerType == MediaOwnerType.Restaurant)
        {
            var restaurant = await _dbContext.Restaurants.FirstOrDefaultAsync(r => r.Id == ownerId, cancellationToken);
            if (restaurant is null)
            {
                return;
            }

            if (coverMedia is null)
            {
                restaurant.CoverImageUrl = null;
                restaurant.CoverImageAlt = null;
            }
            else if (coverMedia.IsCover)
            {
                restaurant.CoverImageUrl = coverMedia.Url;
                restaurant.CoverImageAlt = coverMedia.AltText ?? restaurant.Name;
            }
        }
    }

    private static async Task<string?> ValidateImageAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return "An image file is required.";
        }

        if (file.Length > MaxFileSizeBytes)
        {
            return "Image file exceeds the 5 MB maximum size limit.";
        }

        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return "Only JPG, PNG, and WebP images are allowed.";
        }

        if (!AllowedContentTypes.Contains(file.ContentType))
        {
            return "Invalid image content type. Only image/jpeg, image/png, and image/webp are allowed.";
        }

        var header = new byte[12];
        await using var stream = file.OpenReadStream();
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken);
        if (bytesRead < 4)
        {
            return "Uploaded file is not a valid image.";
        }

        var isJpeg = header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        var isPng = header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47;
        var isWebp = bytesRead >= 12
            && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
            && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50;

        if (!isJpeg && !isPng && !isWebp)
        {
            return "File content does not match a valid JPG, PNG, or WebP image signature.";
        }

        return null;
    }

    private async Task<(string? Url, string? PublicId, string? Error)> StoreImageAsync(
        IFormFile file,
        MediaOwnerType ownerType,
        CancellationToken cancellationToken)
    {
        var cloudinary = CreateCloudinaryClient();
        if (cloudinary is not null)
        {
            await using var stream = file.OpenReadStream();
            var uploadParams = new ImageUploadParams
            {
                File = new FileDescription(file.FileName, stream),
                Folder = $"geez-tour/{ownerType.ToString().ToLowerInvariant()}s",
                Transformation = new Transformation()
                    .Width(1600)
                    .Height(1067)
                    .Crop("limit")
                    .Quality("auto")
                    .FetchFormat("auto")
            };

            var uploadResult = await cloudinary.UploadAsync(uploadParams, cancellationToken);
            if (uploadResult.Error is not null)
            {
                return (null, null, uploadResult.Error.Message);
            }

            return (uploadResult.SecureUrl.ToString(), uploadResult.PublicId, null);
        }

        if (!_environment.IsDevelopment())
        {
            return (null, null, "Cloudinary credentials are not configured.");
        }

        var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
        var folderName = ownerType.ToString().ToLowerInvariant();
        var uploadDir = Path.Combine(webRoot, "uploads", folderName);
        Directory.CreateDirectory(uploadDir);

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var fileName = $"{Guid.NewGuid()}{extension}";
        var fullPath = Path.Combine(uploadDir, fileName);

        await using (var output = File.Create(fullPath))
        {
            await file.CopyToAsync(output, cancellationToken);
        }

        var localPublicId = $"local:{folderName}/{fileName}";
        var localUrl = $"/uploads/{folderName}/{fileName}";
        return (localUrl, localPublicId, null);
    }

    private async Task DeleteStoredFileAsync(Media media)
    {
        if (string.IsNullOrWhiteSpace(media.PublicId))
        {
            return;
        }

        if (media.PublicId.StartsWith("local:", StringComparison.Ordinal))
        {
            var relativePath = media.PublicId["local:".Length..];
            var webRoot = _environment.WebRootPath ?? Path.Combine(_environment.ContentRootPath, "wwwroot");
            var fullPath = Path.Combine(webRoot, "uploads", relativePath);
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
            return;
        }

        var cloudinary = CreateCloudinaryClient();
        if (cloudinary is not null)
        {
            await cloudinary.DestroyAsync(new DeletionParams(media.PublicId));
        }
    }

    private Cloudinary? CreateCloudinaryClient()
    {
        var cloudName = _configuration["Cloudinary:CloudName"];
        var apiKey = _configuration["Cloudinary:ApiKey"];
        var apiSecret = _configuration["Cloudinary:ApiSecret"];

        if (string.IsNullOrWhiteSpace(cloudName) ||
            string.IsNullOrWhiteSpace(apiKey) ||
            string.IsNullOrWhiteSpace(apiSecret) ||
            cloudName.StartsWith("your-", StringComparison.OrdinalIgnoreCase) ||
            apiKey.StartsWith("your-", StringComparison.OrdinalIgnoreCase) ||
            apiSecret.StartsWith("your-", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return new Cloudinary(new Account(cloudName, apiKey, apiSecret))
        {
            Api = { Secure = true }
        };
    }

    private static MediaItemDto MapItem(Media m)
    {
        return new MediaItemDto(
            m.Id,
            m.OwnerType.ToString(),
            m.OwnerId,
            m.Url,
            m.PublicId,
            m.AltText,
            m.SortOrder,
            m.IsCover,
            m.UploadedBy,
            m.CreatedAt);
    }
}
