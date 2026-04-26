using TestProject_MapLarge.Services;

namespace TestProject.Tests;

public class PathValidatorTests
{
    [Fact]
    public void IsPathSafe_ValidPath_ReturnsTrue()
    {
        // Arrange
        var baseDir = Path.GetTempPath();
        var validator = new PathValidator(baseDir);
        var safePath = Path.Combine(baseDir, "subfolder");

        // Act
        var result = validator.IsPathSafe(safePath);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public void IsPathSafe_DirectoryTraversalAttack_ReturnsFalse()
    {
        // Arrange
        var baseDir = Path.Combine(Path.GetTempPath(), "browsable");
        var validator = new PathValidator(baseDir);
        var maliciousPath = Path.Combine(baseDir, "..", "..", "etc", "passwd");

        // Act
        var result = validator.IsPathSafe(maliciousPath);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsPathSafe_PathOutsideBase_ReturnsFalse()
    {
        // Arrange
        var baseDir = Path.Combine(Path.GetTempPath(), "browsable");
        var validator = new PathValidator(baseDir);
        var outsidePath = Path.Combine(Path.GetTempPath(), "other-folder");

        // Act
        var result = validator.IsPathSafe(outsidePath);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void IsPathSafe_NestedValidPath_ReturnsTrue()
    {
        // Arrange
        var baseDir = Path.GetTempPath();
        var validator = new PathValidator(baseDir);
        var nestedPath = Path.Combine(baseDir, "folder1", "folder2", "folder3");

        // Act
        var result = validator.IsPathSafe(nestedPath);

        // Assert
        Assert.True(result);
    }
}
