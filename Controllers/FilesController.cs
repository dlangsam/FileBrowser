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

    // Constructor - dependency injection happens here
    public FilesController(IOptions<FileSystemOptions> options)
    {
        _baseDirectory = options.Value.HomeDirectory;
    }

    [HttpGet("browse")]
    public IActionResult Browse([FromQuery] string? path)
    {
        // Use configured base directory instead of hardcoded value
        var baseDir = _baseDirectory;

        // Combine with requested path (like File.join in Ruby)
        var directoryPath = string.IsNullOrEmpty(path)
            ? baseDir
            : Path.Combine(baseDir, path);

        // SECURITY: Validate path to prevent directory traversal attacks
        var validator = new PathValidator(baseDir);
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

        // Get directories (like Dir.glob('*') in Ruby, but for directories only)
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
        }

        // Get files (like Dir.glob('*') in Ruby, but for files only)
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
        }

        return Ok(items);
    }
}
