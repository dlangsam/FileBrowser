using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject_MapLarge.Services;

public enum FileUploadStatus
{
    Success,
    NoFile,
    FileTooLarge,
    ExtensionNotAllowed,
    InvalidPath,
    DirectoryNotFound
}

public sealed record FileUploadResult
{
    public FileUploadStatus Status { get; init; }
    public string? FileName { get; init; }
    public string? Path { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<string>? AllowedExtensions { get; init; }
    public long MaxFileSizeBytes { get; init; }

    public bool Succeeded => Status == FileUploadStatus.Success;
}

public class FileUploadService :IFileUploadService<FileUploadResult>

{
    private readonly FileSystemOptions _fileSystemOptions;

    public FileUploadService(IOptions<FileSystemOptions> options)
    {
        _fileSystemOptions = options.Value;
    }

    public async Task<FileUploadResult> UploadAsync(IFormFile file, string? path, IStorage storage)
    {
        if (file == null || file.Length == 0)
        {
            return new FileUploadResult
            {
                Status = FileUploadStatus.NoFile,
                Error = "No file provided"
            };
        }

        // Validate file size
        if (file.Length > _fileSystemOptions.MaxUploadSizeBytes)
        {
            return new FileUploadResult
            {
                Status = FileUploadStatus.FileTooLarge,
                MaxFileSizeBytes = _fileSystemOptions.MaxUploadSizeBytes,
                Error = $"File size exceeds maximum allowed size of {_fileSystemOptions.MaxUploadSizeBytes / (1024 * 1024)} MB"
            };
        }

        // Validate file extension
        var extension = Path.GetExtension(file.FileName).ToLower();
        if (!_fileSystemOptions.AllowedExtensions.Contains(extension))
        {
            return new FileUploadResult
            {
                Status = FileUploadStatus.ExtensionNotAllowed,
                AllowedExtensions = _fileSystemOptions.AllowedExtensions.ToList(),
                Error = $"File type '{extension}' is not allowed"
            };
        }

        // The active strategy decides where files live
        var rootDirectory = Path.GetFullPath(storage.RootPath);

        // Build target directory path
        var targetDirectory = string.IsNullOrEmpty(path)
            ? rootDirectory
            : Path.Combine(rootDirectory, path);

        // SECURITY: Validate path
        var validator = new PathValidator(rootDirectory);
        if (!validator.IsPathSafe(targetDirectory))
        {
            return new FileUploadResult
            {
                Status = FileUploadStatus.InvalidPath,
                Error = "Access denied: Invalid path"
            };
        }

        // Check if directory exists
        if (!Directory.Exists(targetDirectory))
        {
            return new FileUploadResult
            {
                Status = FileUploadStatus.DirectoryNotFound,
                Error = "Directory not found"
            };
        }

        // Sanitize filename
        var sanitizedFileName = SanitizeFileName(file.FileName);
        var targetFilePath = Path.Combine(targetDirectory, sanitizedFileName);

        // Handle duplicate filenames
        if (System.IO.File.Exists(targetFilePath))
        {
            var nameWithoutExt = Path.GetFileNameWithoutExtension(sanitizedFileName);
            var ext = Path.GetExtension(sanitizedFileName);
            var counter = 1;

            while (System.IO.File.Exists(targetFilePath))
            {
                sanitizedFileName = $"{nameWithoutExt}_{counter}{ext}";
                targetFilePath = Path.Combine(targetDirectory, sanitizedFileName);
                counter++;
            }
        }

        // Save file
        using (var stream = new FileStream(targetFilePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        return new FileUploadResult
        {
            Status = FileUploadStatus.Success,
            FileName = sanitizedFileName,
            Path = string.IsNullOrEmpty(path) ? sanitizedFileName : Path.Combine(path, sanitizedFileName)
        };
    }

    // Helper method to sanitize filenames
    private static string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(sanitized) ? "file" : sanitized;
    }
}
