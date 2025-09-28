using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using LibraryManagement.Web.Services;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.Web.Pages.Books;

public class CreateModel : PageModel
{
    private readonly IBookApiService _bookApiService;
    private readonly ILogger<CreateModel> _logger;

    public CreateModel(IBookApiService bookApiService, ILogger<CreateModel> logger)
    {
        _bookApiService = bookApiService;
        _logger = logger;
    }

    [BindProperty]
    public CreateBookDto Book { get; set; } = new CreateBookDto();

    public void OnGet()
    {
        Book.PublishedDate = DateTime.Today;
        Book.TotalCopies = 1;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        try
        {
            var createdBook = await _bookApiService.CreateBookAsync(Book);
            TempData["SuccessMessage"] = $"Book '{createdBook.Title}' has been added successfully!";
            return RedirectToPage("Index");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Error creating book");
            ModelState.AddModelError(string.Empty, "An error occurred while adding the book. Please try again.");
            return Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error creating book");
            ModelState.AddModelError(string.Empty, "An unexpected error occurred. Please try again.");
            return Page();
        }
    }
}
