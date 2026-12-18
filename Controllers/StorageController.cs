using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject_MapLarge.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StorageController : ControllerBase
{
    private readonly StorageContext _storageContext;
    private readonly FileSystemOptions _fileSystemOptions;

    public StorageController(StorageContext storageContext, IOptions<FileSystemOptions> options)
    {
        _storageContext = storageContext;
        _fileSystemOptions = options.Value;
    }

    [HttpGet("choose")]
    public IActionResult ChooseStorage([FromQuery] string? storage)
    {
        try
        {
            _storageContext.SetStorage(storage);

            return Ok(new
            {
                storage = _storageContext.Storage.GetType().Name,
                rootPath = _storageContext.RootPath
            });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost("external")]
    public IActionResult SetExternalStorage([FromBody] ExternalStorageRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Path))
        {
            return BadRequest(new { error = "Path is required" });
        }

        var path = Path.GetFullPath(request.Path.Trim().Trim('"'));
        if (!Directory.Exists(path))
        {
            return BadRequest(new { error = "Directory not found" });
        }

        _fileSystemOptions.ExternalDirectory = path;

        return Ok(new
        {
            storage = "ExternalStorage",
            rootPath = path
        });
    }
}

public class ExternalStorageRequest
{
    public string? Path { get; set; }
}
