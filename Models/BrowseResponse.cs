namespace TestProject_MapLarge.Models;

public class BrowseResponse
{
    public string CurrentPath { get; set; } = string.Empty;
    public List<FileItemDto> Items { get; set; } = new();
    public StatsDto Stats { get; set; } = new();
}
