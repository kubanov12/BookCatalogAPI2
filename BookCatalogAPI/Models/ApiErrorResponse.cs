
namespace BookCatalogAPI.Models;

/// <summary>
/// Модель ответа API при возникновении ошибки.
/// </summary>
public class ApiErrorResponse
{
    public string Message { get; set; } = string.Empty;
}
