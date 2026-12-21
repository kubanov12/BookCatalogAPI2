
using Microsoft.AspNetCore.Mvc;
using BookCatalogAPI.Models;
using BookCatalogAPI.Services;

namespace BookCatalogAPI.Controllers;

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

    [HttpGet]
    public IActionResult GetBooks()
    {
        return Ok(Books);
    }

    [HttpGet("{id:int}")]
    public IActionResult GetBookById(int id)
    {
        var book = Books.FirstOrDefault(b => b.Id == id);

        if (book == null)
        {
            return NotFound(new
            {
                Message = "Книга не найдена."
            });
        }

        return Ok(book);
    }

    [HttpPost]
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
