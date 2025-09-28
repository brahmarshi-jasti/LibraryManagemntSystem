using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LibraryManagement.Web.Services;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.Web.Pages.Books;

public class IndexModel : PageModel
{
    private readonly IBookApiService _bookApiService;
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(IBookApiService bookApiService, ILogger<IndexModel> logger)
    {
        _bookApiService = bookApiService;
        _logger = logger;
    }

    public IEnumerable<BookDto> Books { get; set; } = new List<BookDto>();

    [BindProperty(SupportsGet = true)]
    public string? SearchTerm { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? CategoryFilter { get; set; }

    [BindProperty(SupportsGet = true)]
    public int Page { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = 10;

    public int CurrentPage { get; set; }
    public int TotalPages { get; set; }

    public async Task OnGetAsync()
    {
        try
        {
            CurrentPage = Page;

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                Books = await _bookApiService.SearchBooksAsync(SearchTerm, Page, PageSize);
            }
            else
            {
                Books = await _bookApiService.GetBooksAsync(Page, PageSize, CategoryFilter);
            }

            // Calculate total pages (simplified - in a real app you'd get this from the API)
            var totalBooks = Books.Count();
            TotalPages = Math.Max(1, (int)Math.Ceiling(totalBooks / (double)PageSize));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading books");
            Books = new List<BookDto>();
            TotalPages = 1;
        }
    }
}
