
using System.Text.Json;
using BookCatalogAPI.Models;

namespace BookCatalogAPI.Services;

public class GoogleBooksService
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;

    public GoogleBooksService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;

        _apiKey = configuration["GoogleBooks:ApiKey"]
            ?? throw new InvalidOperationException(
                "Не настроен Google Books API Key.");
    }

    public async Task<Book?> GetBookByIsbnAsync(string isbn)
    {
        string url =
            $"https://www.googleapis.com/books/v1/volumes?q=isbn:{Uri.EscapeDataString(isbn)}&key={Uri.EscapeDataString(_apiKey)}";

        var response = await _httpClient.GetAsync(url);

        if (!response.IsSuccessStatusCode)
        {
            string error = await response.Content.ReadAsStringAsync();

            throw new HttpRequestException(
                $"Google Books API вернул ошибку {(int)response.StatusCode}: {error}");
        }

        var json = await response.Content.ReadAsStringAsync();

        using var document = JsonDocument.Parse(json);

        var root = document.RootElement;

        if (!root.TryGetProperty("items", out var items) ||
            items.GetArrayLength() == 0)
            return null;

        var volumeInfo = items[0].GetProperty("volumeInfo");

        string title = volumeInfo.TryGetProperty("title", out var titleElement)
            ? titleElement.GetString() ?? "Неизвестно"
            : "Неизвестно";

        string author = "Неизвестно";

        if (volumeInfo.TryGetProperty("authors", out var authors) &&
            authors.GetArrayLength() > 0)
            author = authors[0].GetString() ?? "Неизвестно";

        string genre = "Не определён";

        if (volumeInfo.TryGetProperty("categories", out var categories) &&
            categories.GetArrayLength() > 0)
            genre = categories[0].GetString() ?? "Не определён";

        string description =
            volumeInfo.TryGetProperty("description", out var desc)
                ? desc.GetString() ?? ""
                : "";

        int year = 0;

        if (volumeInfo.TryGetProperty("publishedDate", out var date))
        {
            string publishedDate = date.GetString() ?? "";

            if (publishedDate.Length >= 4 &&
                int.TryParse(publishedDate[..4], out int parsedYear))
                year = parsedYear;
        }

        return new Book
        {
            ISBN = isbn,
            Title = title,
            Author = author,
            Genre = genre,
            PublicationYear = year,
            Description = description
        };
    }
}
