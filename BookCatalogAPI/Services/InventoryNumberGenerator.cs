
using BookCatalogAPI.Models;

namespace BookCatalogAPI.Services;

public class InventoryNumberGenerator
{
    private int _counter = 0;

    private readonly Dictionary<string, (string Code, string Shelf)> _genreRules =
        new(StringComparer.OrdinalIgnoreCase)
        {
            { "детская литература", ("DET", "01") },
            { "fiction", ("FIC", "02") },
            { "роман", ("ROM", "03") },
            { "научная литература", ("SCI", "04") },
            { "история", ("HIS", "05") }
        };

    private readonly HashSet<string> _generatedNumbers = new();

    public string GenerateNumber(Book book)
    {
        string genreCode = "OTH";
        string shelfNumber = "06";

        foreach (var rule in _genreRules)
        {
            if (book.Genre.Contains(
                rule.Key, StringComparison.OrdinalIgnoreCase))
            {
                genreCode = rule.Value.Code;
                shelfNumber = rule.Value.Shelf;
                break;
            }
        }

        string authorInitial = GetAuthorInitial(book.Author);

        string inventoryNumber;

        do
        {
            _counter++;

            inventoryNumber =
                $"{genreCode}-{shelfNumber}-{authorInitial}-{_counter:D4}";

        } while (!_generatedNumbers.Add(inventoryNumber));

        return inventoryNumber;
    }

    private string GetAuthorInitial(string author)
    {
        if (string.IsNullOrWhiteSpace(author))
            return "X";

        string[] parts = author.Trim().Split(
            ' ', StringSplitOptions.RemoveEmptyEntries);

        return parts[^1][0].ToString().ToUpperInvariant();
    }
}
