using Microsoft.AspNetCore.Http;

namespace StudentHub.Services;

public interface IImageUploadService
{
    Task<ImageUploadResult> SaveAsync(IFormFile file, CancellationToken cancellationToken = default);
    Task DeleteAsync(string? webPath, CancellationToken cancellationToken = default);
}

public sealed record ImageUploadResult(bool IsSuccess, string? WebPath, string? Error)
{
    public static ImageUploadResult Success(string webPath) => new(true, webPath, null);
    public static ImageUploadResult Failure(string error) => new(false, null, error);
}
