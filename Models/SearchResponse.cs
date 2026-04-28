namespace TestProject_MapLarge.Models;

public class SearchResponse
{
    public string Query { get; set; } = string.Empty;
    public string SearchPath { get; set; } = string.Empty;
    public List<FileItemDto> Results { get; set; } = new();
    public int TotalResults { get; set; }
}
