using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject_MapLarge.Services;

public interface IFileUploadService<T>
{
    Task<T> UploadAsync(IFormFile file, string? path, IStorage storage);
}
