using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Models;
using TestProject_MapLarge.Services;

namespace TestProject_MapLarge.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly string _baseDirectory;
    private readonly FileSystemOptions _fileSystemOptions;

    public FilesController(IOptions<FileSystemOptions> options)
    {
        _fileSystemOptions = options.Value;
        _baseDirectory = _fileSystemOptions.HomeDirectory;
    }

    [HttpGet("browse")]
    public IActionResult Browse([FromQuery] string? path)
    {
        var directoryPath = string.IsNullOrEmpty(path)
            ? _baseDirectory
            : Path.Combine(_baseDirectory, path);

        // SECURITY: Validate path to prevent directory traversal attacks
        var validator = new PathValidator(_baseDirectory);
        if (!validator.IsPathSafe(directoryPath))
        {
            return StatusCode(403, new { error = "Access denied: Invalid path" });
        }

        // Check if directory exists
        if (!Directory.Exists(directoryPath))
        {
            return NotFound(new { error = "Directory not found" });
        }

        var items = new List<FileItemDto>();
        var stats = new StatsDto();

        foreach (var dir in Directory.EnumerateDirectories(directoryPath))
        {
            var dirInfo = new DirectoryInfo(dir);
            var relativePath = string.IsNullOrEmpty(path)
                ? dirInfo.Name
                : Path.Combine(path, dirInfo.Name);

            items.Add(new FileItemDto
            {
                Name = dirInfo.Name,
                Path = relativePath,
                IsDirectory = true,
                Size = 0,
                LastModified = dirInfo.LastWriteTime
            });

            stats.TotalFolders++;
        }

        foreach (var file in Directory.EnumerateFiles(directoryPath))
        {
            var fileInfo = new FileInfo(file);
            var relativePath = string.IsNullOrEmpty(path)
                ? fileInfo.Name
                : Path.Combine(path, fileInfo.Name);

            items.Add(new FileItemDto
            {
                Name = fileInfo.Name,
                Path = relativePath,
                IsDirectory = false,
                Size = fileInfo.Length,
                LastModified = fileInfo.LastWriteTime
            });

            stats.TotalFiles++;
            stats.TotalSize += fileInfo.Length;
        }

        var response = new BrowseResponse
        {
            CurrentPath = path ?? "/",
            Items = items,
            Stats = stats
        };

        return Ok(response);
    }

    [HttpGet("download")]
    public IActionResult Download([FromQuery] string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return BadRequest(new { error = "Path parameter is required" });
        }

        // Combine with base directory
        var filePath = Path.Combine(_baseDirectory, path);

        // SECURITY: Validate path
        var validator = new PathValidator(_baseDirectory);
        if (!validator.IsPathSafe(filePath))
        {
            return StatusCode(403, new { error = "Access denied: Invalid path" });
        }

        // Check if file exists
        if (!System.IO.File.Exists(filePath))
        {
            return NotFound(new { error = "File not found" });
        }

        // Get file info for content type detection
        var fileInfo = new FileInfo(filePath);
        var fileName = fileInfo.Name;

        // Return file as download
        var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        return File(fileStream, "application/octet-stream", fileName);
    }

    [HttpPost("upload")]
    public async Task<IActionResult> Upload([FromForm] IFormFile file, [FromForm] string? path)
    {
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = "No file provided" });
        }

        // Validate file size
        if (file.Length > _fileSystemOptions.MaxUploadSizeBytes)
        {
            var maxSizeMB = _fileSystemOptions.MaxUploadSizeBytes / (1024 * 1024);
            return BadRequest(new { error = $"File size exceeds maximum allowed size of {maxSizeMB} MB" });
        }

        // Validate file extension
        var extension = Path.GetExtension(file.FileName).ToLower();
        if (!_fileSystemOptions.AllowedExtensions.Contains(extension))
        {
            return BadRequest(new {
                error = $"File type '{extension}' is not allowed",
                allowedTypes = string.Join(", ", _fileSystemOptions.AllowedExtensions)
            });
        }

        // Build target directory path
        var targetDirectory = string.IsNullOrEmpty(path)
            ? _baseDirectory
            : Path.Combine(_baseDirectory, path);

        // SECURITY: Validate path
        var validator = new PathValidator(_baseDirectory);
        if (!validator.IsPathSafe(targetDirectory))
        {
            return StatusCode(403, new { error = "Access denied: Invalid path" });
        }

        // Check if directory exists
        if (!Directory.Exists(targetDirectory))
        {
            return NotFound(new { error = "Directory not found" });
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

        return Ok(new
        {
            message = "File uploaded successfully",
            fileName = sanitizedFileName,
            path = string.IsNullOrEmpty(path) ? sanitizedFileName : Path.Combine(path, sanitizedFileName)
        });
    }

    [HttpGet("search")]
    public IActionResult Search([FromQuery] string query, [FromQuery] string? path)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest(new { error = "Query parameter is required" });
        }

        // Build search directory path
        var searchDirectory = string.IsNullOrEmpty(path)
            ? _baseDirectory
            : Path.Combine(_baseDirectory, path);

        // SECURITY: Validate path
        var validator = new PathValidator(_baseDirectory);
        if (!validator.IsPathSafe(searchDirectory))
        {
            return StatusCode(403, new { error = "Access denied: Invalid path" });
        }

        // Check if directory exists
        if (!Directory.Exists(searchDirectory))
        {
            return NotFound(new { error = "Directory not found" });
        }

        // Search recursively
        var results = new List<FileItemDto>();
        SearchRecursive(searchDirectory, query.ToLower(), path ?? string.Empty, results);

        return Ok(new SearchResponse
        {
            Query = query,
            SearchPath = path ?? "/",
            Results = results.OrderBy(r => r.Name).ToList(),
            TotalResults = results.Count
        });
    }

    // Recursive search helper
    private void SearchRecursive(string directory, string query, string relativePath, List<FileItemDto> results)
    {
        try
        {
            // Search files
            foreach (var file in Directory.EnumerateFiles(directory))
            {
                var fileInfo = new FileInfo(file);
                if (fileInfo.Name.ToLower().Contains(query))
                {
                    var itemRelativePath = string.IsNullOrEmpty(relativePath)
                        ? fileInfo.Name
                        : Path.Combine(relativePath, Path.GetRelativePath(Path.Combine(_baseDirectory, relativePath), file));

                    results.Add(new FileItemDto
                    {
                        Name = fileInfo.Name,
                        Path = itemRelativePath.Replace("\\", "/"),
                        IsDirectory = false,
                        Size = fileInfo.Length,
                        LastModified = fileInfo.LastWriteTime
                    });
                }
            }

            // Search directories
            foreach (var dir in Directory.EnumerateDirectories(directory))
            {
                var dirInfo = new DirectoryInfo(dir);
                if (dirInfo.Name.ToLower().Contains(query))
                {
                    var itemRelativePath = string.IsNullOrEmpty(relativePath)
                        ? dirInfo.Name
                        : Path.Combine(relativePath, Path.GetRelativePath(Path.Combine(_baseDirectory, relativePath), dir));

                    results.Add(new FileItemDto
                    {
                        Name = dirInfo.Name,
                        Path = itemRelativePath.Replace("\\", "/"),
                        IsDirectory = true,
                        Size = 0,
                        LastModified = dirInfo.LastWriteTime
                    });
                }

                // Recurse into subdirectory with updated relative path
                var subRelativePath = string.IsNullOrEmpty(relativePath)
                    ? dirInfo.Name
                    : Path.Combine(relativePath, dirInfo.Name);
                SearchRecursive(dir, query, subRelativePath, results);
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Skip directories we don't have permission to access
        }
        catch (DirectoryNotFoundException)
        {
            // Skip directories that were deleted during enumeration
        }
    }

    // Helper method to sanitize filenames
    private string SanitizeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return string.IsNullOrWhiteSpace(sanitized) ? "file" : sanitized;
    }
}
