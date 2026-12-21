
namespace BookCatalogAPI.Models;

public class CatalogingResult
{
    public bool Success { get; set; }

    public string Message { get; set; } = string.Empty;

    public Book? Book { get; set; }
}
