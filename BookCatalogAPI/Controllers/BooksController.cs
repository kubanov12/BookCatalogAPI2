
using Microsoft.AspNetCore.Mvc;
using BookCatalogAPI.Models;
using BookCatalogAPI.Services;

namespace BookCatalogAPI.Controllers;

/// <summary>
/// Контроллер для управления каталогом книг.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class BooksController : ControllerBase
{
    private static readonly List<Book> Books = new();

    private static int _nextId = 1;

    private readonly GoogleBooksService _googleBooksService;
    private readonly InventoryNumberGenerator _numberGenerator;


    public BooksController(
        GoogleBooksService googleBooksService,
        InventoryNumberGenerator numberGenerator)
    {
        _googleBooksService = googleBooksService;
        _numberGenerator = numberGenerator;
    }

    /// <summary>
    /// Получает список всех книг каталога.
    /// </summary>
    /// <returns>Список книг.</returns>
    /// <response code="200">Список книг успешно получен.</response>
    [HttpGet]
    [ProducesResponseType(typeof(List<Book>), StatusCodes.Status200OK)]
    public IActionResult GetBooks()
    {
        return Ok(Books);
    }

    /// <summary>
    /// Получает информацию о книге по её идентификатору.
    /// </summary>
    /// <param name="id">Уникальный идентификатор книги.</param>
    /// <returns>Информация о найденной книге.</returns>
    /// <response code="200">Книга успешно найдена.</response>
    /// <response code="404">Книга с указанным идентификатором не найдена.</response>
    [HttpGet("{id:int}")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(Book), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public IActionResult GetBookById(int id)
    {
        var book = Books.FirstOrDefault(b => b.Id == id);

        if (book == null)
        {
            return NotFound(new ApiErrorResponse
            {
                Message = "Книга не найдена."
            });
        }

        return Ok(book);
    }

    /// <summary>
    /// Добавляет новую книгу в каталог по ISBN.
    /// Данные о книге загружаются через Google Books API,
    /// после чего генерируется инвентарный номер.
    /// </summary>
    /// <param name="request">Запрос, содержащий ISBN книги.</param>
    /// <returns>Результат каталогизации и информация о добавленной книге.</returns>
    /// <response code="201">Книга успешно добавлена в каталог.</response>
    /// <response code="400">ISBN не указан или пуст.</response>
    /// <response code="404">Книга не найдена по указанному ISBN.</response>
    /// <response code="409">Книга с таким ISBN уже существует.</response>
    /// <response code="503">Сервис Google Books API недоступен.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CatalogingResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CatalogingResult), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(CatalogingResult), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(CatalogingResult), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(CatalogingResult), StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> AddBook(
        [FromBody] CatalogingRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.ISBN))
        {
            return BadRequest(new CatalogingResult
            {
                Success = false,
                Message = "ISBN не может быть пустым."
            });
        }

        if (Books.Any(b => b.ISBN == request.ISBN))
        {
            return Conflict(new CatalogingResult
            {
                Success = false,
                Message = "Книга с таким ISBN уже существует."
            });
        }

        Book? book;

        try
        {
            book = await _googleBooksService.GetBookByIsbnAsync(
                request.ISBN.Trim());
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new CatalogingResult
            {
                Success = false,
                Message = "Не удалось подключиться к Google Books API."
            });
        }

        if (book == null)
        {
            return NotFound(new CatalogingResult
            {
                Success = false,
                Message = "Книга не найдена. Проверьте ISBN."
            });
        }

        book.Id = _nextId++;

        book.InventoryNumber = _numberGenerator.GenerateNumber(book);

        Books.Add(book);

        return CreatedAtAction(
            nameof(GetBookById),
            new { id = book.Id },
            new CatalogingResult
            {
                Success = true,
                Message = "Книга успешно добавлена в каталог.",
                Book = book
            });
    }
}
