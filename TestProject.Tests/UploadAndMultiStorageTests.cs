using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Controllers;
using TestProject_MapLarge.Services;
using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject.Tests;

/// <summary>
/// Upload pipeline (FilesController -> FileUploadService) and the multi-storage
/// strategy layer.
/// </summary>
public class UploadAndMultiStorageTests : IDisposable
{
    private readonly string _root;
    private readonly string _externalRoot;
    private readonly FileSystemOptions _options;
    private readonly FileUploadService _service;
    private readonly Storages.InternalStorage _internal;
    private readonly Storages.ExternalStorage _external;
    private readonly StorageSelector _selector;
    private readonly FilesController _controller;

    public UploadAndMultiStorageTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "FileBrowserUploadTests_" + Guid.NewGuid());
        _externalRoot = Path.Combine(Path.GetTempPath(), "FileBrowserExternalTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_root);
        Directory.CreateDirectory(Path.Combine(_root, "Docs"));
        Directory.CreateDirectory(_externalRoot);

        _options = new FileSystemOptions
        {
            HomeDirectory = _root,
            ExternalDirectory = _externalRoot,
            MaxUploadSizeBytes = 1024, // 1 KB keeps the size test cheap
            AllowedExtensions = new[] { ".txt", ".pdf", ".png" }
        };

        var wrappedOptions = Options.Create(_options);
        _service = new FileUploadService(wrappedOptions);
        _internal = new Storages.InternalStorage(wrappedOptions);
        _external = new Storages.ExternalStorage(wrappedOptions);
        _selector = new StorageSelector(_internal, _external);
        _controller = new FilesController(_service, _selector);
    }

    // ---------- helpers ----------

    private static IFormFile FileOf(string name, string content = "hello")
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "file", name)
        {
            Headers = new HeaderDictionary(),
            ContentType = "text/plain"
        };
    }

    // ---------- FileUploadService ----------

    [Fact]
    public async Task UploadAsync_ValidFile_SavesItInsideHomeDirectory()
    {
        var result = await _service.UploadAsync(FileOf("note.txt", "hello world"), null, _internal);

        Assert.True(result.Succeeded);
        Assert.Equal(FileUploadStatus.Success, result.Status);
        Assert.Equal("note.txt", result.FileName);
        Assert.Equal("note.txt", result.Path);

        var saved = Path.Combine(_root, "note.txt");
        Assert.True(System.IO.File.Exists(saved));
        Assert.Equal("hello world", await System.IO.File.ReadAllTextAsync(saved));
    }

    [Fact]
    public async Task UploadAsync_SubdirectoryPath_SavesFileThere()
    {
        var result = await _service.UploadAsync(FileOf("report.txt"), "Docs", _internal);

        Assert.True(result.Succeeded);
        Assert.True(System.IO.File.Exists(Path.Combine(_root, "Docs", "report.txt")));
        Assert.Equal(Path.Combine("Docs", "report.txt"), result.Path);
    }

    [Fact]
    public async Task UploadAsync_DuplicateName_KeepsBothFiles()
    {
        await _service.UploadAsync(FileOf("dup.txt", "first"), null, _internal);
        var second = await _service.UploadAsync(FileOf("dup.txt", "second"), null, _internal);

        Assert.True(second.Succeeded);
        Assert.Equal("dup_1.txt", second.FileName);
        Assert.Equal("first", await System.IO.File.ReadAllTextAsync(Path.Combine(_root, "dup.txt")));
        Assert.Equal("second", await System.IO.File.ReadAllTextAsync(Path.Combine(_root, "dup_1.txt")));
    }

    [Fact]
    public async Task UploadAsync_DisallowedExtension_IsRejected()
    {
        var result = await _service.UploadAsync(FileOf("virus.exe"), null, _internal);

        Assert.Equal(FileUploadStatus.ExtensionNotAllowed, result.Status);
        Assert.Contains(".txt", result.AllowedExtensions!);
        Assert.False(System.IO.File.Exists(Path.Combine(_root, "virus.exe")));
    }

    [Fact]
    public async Task UploadAsync_OversizedFile_IsRejected()
    {
        var result = await _service.UploadAsync(FileOf("big.txt", new string('x', 5000)), null, _internal);

        Assert.Equal(FileUploadStatus.FileTooLarge, result.Status);
        Assert.Equal(1024, result.MaxFileSizeBytes);
        Assert.False(System.IO.File.Exists(Path.Combine(_root, "big.txt")));
    }

    [Fact]
    public async Task UploadAsync_PathOutsideHome_IsRejected()
    {
        var result = await _service.UploadAsync(FileOf("escape.txt"), "../../escape", _internal);

        Assert.Equal(FileUploadStatus.InvalidPath, result.Status);
    }

    [Fact]
    public async Task UploadAsync_MissingDirectory_ReturnsDirectoryNotFound()
    {
        var result = await _service.UploadAsync(FileOf("x.txt"), "NoSuchFolder", _internal);

        Assert.Equal(FileUploadStatus.DirectoryNotFound, result.Status);
    }

    [Fact]
    public async Task UploadAsync_EmptyFile_ReturnsNoFile()
    {
        var result = await _service.UploadAsync(FileOf("empty.txt", ""), null, _internal);

        Assert.Equal(FileUploadStatus.NoFile, result.Status);
    }

    [Fact]
    public async Task UploadAsync_ExternalStorage_SavesInExternalDirectory()
    {
        var result = await _service.UploadAsync(FileOf("outside.txt", "body"), null, _external);

        Assert.True(result.Succeeded);
        Assert.True(System.IO.File.Exists(Path.Combine(_externalRoot, "outside.txt")));
        Assert.False(System.IO.File.Exists(Path.Combine(_root, "outside.txt")));
    }

    // ---------- FilesController.Upload ----------

    [Fact]
    public async Task Upload_ReturnsTheCompletedUploadResult_NotAPendingTask()
    {
        var actionResult = await _controller.Upload(FileOf("via-controller.txt", "body"), null, null);

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var payload = Assert.IsType<FileUploadResult>(ok.Value);
        Assert.True(payload.Succeeded);
        Assert.True(System.IO.File.Exists(Path.Combine(_root, "via-controller.txt")));
    }

    [Fact]
    public async Task Upload_WithExternalStorage_SavesInExternalDirectory()
    {
        var actionResult = await _controller.Upload(FileOf("via-controller.txt", "body"), null, "ExternalStorage");

        var ok = Assert.IsType<OkObjectResult>(actionResult);
        var payload = Assert.IsType<FileUploadResult>(ok.Value);
        Assert.True(payload.Succeeded);
        Assert.True(System.IO.File.Exists(Path.Combine(_externalRoot, "via-controller.txt")));
        Assert.False(System.IO.File.Exists(Path.Combine(_root, "via-controller.txt")));
    }

    [Fact]
    public async Task Upload_WithUnknownStorage_ReturnsBadRequest()
    {
        var actionResult = await _controller.Upload(FileOf("ignored.txt"), null, "Bogus");

        Assert.IsType<BadRequestObjectResult>(actionResult);
    }

    // ---------- MultiStorage ----------

    [Theory]
    [InlineData("InternalStorage", typeof(Storages.InternalStorage))]
    [InlineData("ExternalStorage", typeof(Storages.ExternalStorage))]
    [InlineData("internal", typeof(Storages.InternalStorage))]
    [InlineData("external", typeof(Storages.ExternalStorage))]
    public void SelectStorage_KnownValue_ReturnsItsStrategy(string value, Type expected)
    {
        Assert.IsType(expected, _selector.SelectStorage(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void SelectStorage_EmptyValue_FallsBackToInternal(string? value)
    {
        Assert.IsType<Storages.InternalStorage>(_selector.SelectStorage(value));
    }

    [Fact]
    public void SelectStorage_UnknownValue_Throws()
    {
        Assert.Throws<ArgumentException>(() => _selector.SelectStorage("ExternalDrive"));
    }

    [Fact]
    public void SelectStorage_IsCaseInsensitive()
    {
        Assert.IsType<Storages.ExternalStorage>(_selector.SelectStorage("externalstorage"));
    }

    [Fact]
    public void StorageStrategies_ReturnTheirConfiguredRoots()
    {
        Assert.Equal(_root, _internal.RootPath);
        Assert.Equal(_externalRoot, _external.RootPath);
    }

    [Fact]
    public void StorageContext_DelegatesToTheChosenStrategy()
    {
        var context = new StorageContext(_selector);

        Assert.Same(_internal, context.Storage);
        Assert.Equal(_root, context.RootPath);

        context.SetStorage("ExternalStorage");
        Assert.Equal(_externalRoot, context.RootPath);
    }

    [Fact]
    public void ChooseStorage_KnownValue_ReturnsOkWithSelectedStorage()
    {
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.ChooseStorage("ExternalStorage") as OkObjectResult;

        Assert.NotNull(result);
        var json = JsonSerializer.Serialize(result!.Value);
        Assert.Contains("ExternalStorage", json);
    }

    [Fact]
    public void ChooseStorage_UnknownValue_ReturnsBadRequest()
    {
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.ChooseStorage("Bogus");

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void ChooseStorage_ExternalWithoutPath_ReturnsBadRequest()
    {
        _options.ExternalDirectory = null;
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.ChooseStorage("ExternalStorage");

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public void SetExternalStorage_ValidDirectory_StoresPathInOptions()
    {
        _options.ExternalDirectory = null;
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.SetExternalStorage(new ExternalStorageRequest { Path = _externalRoot }) as OkObjectResult;

        Assert.NotNull(result);
        Assert.Equal(Path.GetFullPath(_externalRoot), _options.ExternalDirectory);
        Assert.Contains("ExternalStorage", JsonSerializer.Serialize(result!.Value));
    }

    [Fact]
    public void SetExternalStorage_MissingDirectory_ReturnsBadRequest()
    {
        _options.ExternalDirectory = null;
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.SetExternalStorage(new ExternalStorageRequest
        {
            Path = Path.Combine(_externalRoot, "DoesNotExist")
        });

        Assert.IsType<BadRequestObjectResult>(result);
        Assert.Null(_options.ExternalDirectory);
    }

    [Fact]
    public void SetExternalStorage_EmptyPath_ReturnsBadRequest()
    {
        var controller = new StorageController(new StorageContext(_selector), Options.Create(_options));

        var result = controller.SetExternalStorage(new ExternalStorageRequest { Path = "  " });

        Assert.IsType<BadRequestObjectResult>(result);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }

        if (Directory.Exists(_externalRoot))
        {
            Directory.Delete(_externalRoot, recursive: true);
        }
    }
}
