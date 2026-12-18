using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TestProject_MapLarge.Configuration;
using TestProject_MapLarge.Controllers;
using TestProject_MapLarge.Services;
using TestProject_MapLarge.Services.MultiStorage;

namespace TestProject.Tests;

public class FilesControllerTests : IDisposable
{
    private readonly string _testDirectory;
    private readonly FilesController _controller;

    public FilesControllerTests()
    {
        // Create temporary test directory
        _testDirectory = Path.Combine(Path.GetTempPath(), "FileBrowserTests_" + Guid.NewGuid());
        Directory.CreateDirectory(_testDirectory);

        // Create test files
        Directory.CreateDirectory(Path.Combine(_testDirectory, "TestFolder"));
        File.WriteAllText(Path.Combine(_testDirectory, "test.txt"), "Test content");
        File.WriteAllText(Path.Combine(_testDirectory, "TestFolder", "nested.txt"), "Nested content");

        // Setup controller with test directory
        var options = Options.Create(new FileSystemOptions { HomeDirectory = _testDirectory });
        var selector = new StorageSelector(
            new Storages.InternalStorage(options),
            new Storages.ExternalStorage(options));
        _controller = new FilesController(new FileUploadService(options), selector);
    }

    [Fact]
    public void Browse_RootDirectory_ReturnsItems()
    {
        // Act
        var result = _controller.Browse(null) as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        var response = result.Value as TestProject_MapLarge.Models.BrowseResponse;
        Assert.NotNull(response);
        Assert.NotNull(response.Items);
        Assert.True(response.Items.Count >= 2); // At least test.txt and TestFolder
        Assert.NotNull(response.Stats);
        Assert.True(response.Stats.TotalFiles >= 1);
        Assert.True(response.Stats.TotalFolders >= 1);
    }

    [Fact]
    public void Browse_ValidSubdirectory_ReturnsItems()
    {
        // Act
        var result = _controller.Browse("TestFolder") as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
    }

    [Fact]
    public void Browse_DirectoryTraversal_ReturnsForbidden()
    {
        // Act
        var result = _controller.Browse("../../../etc") as ObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public void Browse_NonExistentDirectory_ReturnsNotFound()
    {
        // Act
        var result = _controller.Browse("DoesNotExist") as NotFoundObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void Download_ValidFile_ReturnsFile()
    {
        // Act
        var result = _controller.Download("test.txt") as FileStreamResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal("application/octet-stream", result.ContentType);
        Assert.Equal("test.txt", result.FileDownloadName);

        // The framework disposes the stream after the response; the test must too
        // so the temporary directory can be deleted in Dispose().
        result.FileStream.Dispose();
    }

    [Fact]
    public void Download_DirectoryTraversal_ReturnsForbidden()
    {
        // Act
        var result = _controller.Download("../../../etc/passwd") as ObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public void Download_NonExistentFile_ReturnsNotFound()
    {
        // Act
        var result = _controller.Download("doesnotexist.txt") as NotFoundObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public void Download_EmptyPath_ReturnsBadRequest()
    {
        // Act
        var result = _controller.Download("") as BadRequestObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void Search_ValidQuery_ReturnsResults()
    {
        // Act
        var result = _controller.Search("test", null) as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        var response = result.Value as TestProject_MapLarge.Models.SearchResponse;
        Assert.NotNull(response);
        Assert.Equal("test", response.Query);
        Assert.NotNull(response.Results);
        Assert.True(response.Results.Count >= 1); // Should find test.txt and TestFolder
        Assert.Equal(response.Results.Count, response.TotalResults);
    }

    [Fact]
    public void Search_NoResults_ReturnsEmptyList()
    {
        // Act
        var result = _controller.Search("nonexistentfile12345", null) as OkObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(200, result.StatusCode);
        var response = result.Value as TestProject_MapLarge.Models.SearchResponse;
        Assert.NotNull(response);
        Assert.Equal("nonexistentfile12345", response.Query);
        Assert.Empty(response.Results);
        Assert.Equal(0, response.TotalResults);
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsBadRequest()
    {
        // Act
        var result = _controller.Search("", null) as BadRequestObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public void Search_DirectoryTraversal_ReturnsForbidden()
    {
        // Act
        var result = _controller.Search("test", "../../../etc") as ObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(403, result.StatusCode);
    }

    [Fact]
    public void Search_NonExistentDirectory_ReturnsNotFound()
    {
        // Act
        var result = _controller.Search("test", "DoesNotExist") as NotFoundObjectResult;

        // Assert
        Assert.NotNull(result);
        Assert.Equal(404, result.StatusCode);
    }

    public void Dispose()
    {
        // Cleanup test directory
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
    }
}
