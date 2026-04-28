namespace TestProject_MapLarge.Configuration;

public class FileSystemOptions
{
    public string HomeDirectory { get; set; } = "./BrowsableFiles";
    public long MaxUploadSizeBytes { get; set; } = 100 * 1024 * 1024; // 100MB
    public string[] AllowedExtensions { get; set; } = new[]
    {
        ".txt", ".pdf", ".docx", ".xlsx", ".jpg", ".png", ".gif", ".bmp"
    };
}
