using Microsoft.EntityFrameworkCore;
using AutoMapper;
using LibraryManagement.Infrastructure.Data;
using LibraryManagement.Infrastructure.Services;
using LibraryManagement.Shared.Models;
using LibraryManagement.Shared.DTOs;

namespace LibraryManagement.BookService.Services;

public interface IBookService
{
    Task<IEnumerable<BookDto>> GetAllBooksAsync(int page = 1, int pageSize = 10, string? category = null);
    Task<BookDto?> GetBookByIdAsync(int id);
    Task<BookDto?> GetBookByISBNAsync(string isbn);
    Task<BookDto> CreateBookAsync(CreateBookDto createBookDto);
    Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto);
    Task<bool> DeleteBookAsync(int id);
    Task<IEnumerable<BookDto>> SearchBooksAsync(string searchTerm, int page = 1, int pageSize = 10);
    Task<bool> UpdateAvailabilityAsync(int bookId, int change);
}

public class BookService : IBookService
{
    private readonly LibraryDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;
    private readonly ILogger<BookService> _logger;

    public BookService(LibraryDbContext context, IMapper mapper, ICacheService cacheService, ILogger<BookService> logger)
    {
        _context = context;
        _mapper = mapper;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IEnumerable<BookDto>> GetAllBooksAsync(int page = 1, int pageSize = 10, string? category = null)
    {
        var cacheKey = CacheKeys.BooksList(page, pageSize, category);
        var cachedBooks = await _cacheService.GetAsync<IEnumerable<BookDto>>(cacheKey);
        
        if (cachedBooks != null)
        {
            _logger.LogInformation("Retrieved books from cache for page {Page}, pageSize {PageSize}, category {Category}", page, pageSize, category);
            return cachedBooks;
        }

        var query = _context.Books.AsQueryable();
        
        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(b => b.Category.ToLower() == category.ToLower());
        }

        var books = await query
            .OrderBy(b => b.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var bookDtos = _mapper.Map<IEnumerable<BookDto>>(books);
        
        await _cacheService.SetAsync(cacheKey, bookDtos, TimeSpan.FromMinutes(15));
        
        _logger.LogInformation("Retrieved {Count} books from database for page {Page}, pageSize {PageSize}, category {Category}", 
            books.Count, page, pageSize, category);
        
        return bookDtos;
    }

    public async Task<BookDto?> GetBookByIdAsync(int id)
    {
        var cacheKey = CacheKeys.BookById(id);
        var cachedBook = await _cacheService.GetAsync<BookDto>(cacheKey);
        
        if (cachedBook != null)
        {
            _logger.LogInformation("Retrieved book {BookId} from cache", id);
            return cachedBook;
        }

        var book = await _context.Books.FindAsync(id);
        
        if (book == null)
        {
            _logger.LogWarning("Book with ID {BookId} not found", id);
            return null;
        }

        var bookDto = _mapper.Map<BookDto>(book);
        await _cacheService.SetAsync(cacheKey, bookDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Retrieved book {BookId} from database", id);
        return bookDto;
    }

    public async Task<BookDto?> GetBookByISBNAsync(string isbn)
    {
        var book = await _context.Books.FirstOrDefaultAsync(b => b.ISBN == isbn);
        
        if (book == null)
        {
            _logger.LogWarning("Book with ISBN {ISBN} not found", isbn);
            return null;
        }

        var bookDto = _mapper.Map<BookDto>(book);
        
        // Cache by ID as well
        var cacheKey = CacheKeys.BookById(book.Id);
        await _cacheService.SetAsync(cacheKey, bookDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Retrieved book with ISBN {ISBN} from database", isbn);
        return bookDto;
    }

    public async Task<BookDto> CreateBookAsync(CreateBookDto createBookDto)
    {
        var book = _mapper.Map<Book>(createBookDto);
        book.AvailableCopies = book.TotalCopies;
        book.CreatedAt = DateTime.UtcNow;
        book.UpdatedAt = DateTime.UtcNow;

        _context.Books.Add(book);
        await _context.SaveChangesAsync();

        var bookDto = _mapper.Map<BookDto>(book);
        
        // Cache the new book
        var cacheKey = CacheKeys.BookById(book.Id);
        await _cacheService.SetAsync(cacheKey, bookDto, TimeSpan.FromHours(1));
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Created new book with ID {BookId}", book.Id);
        return bookDto;
    }

    public async Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto)
    {
        var book = await _context.Books.FindAsync(id);
        
        if (book == null)
        {
            _logger.LogWarning("Book with ID {BookId} not found for update", id);
            return null;
        }

        // Update only non-null properties
        if (!string.IsNullOrEmpty(updateBookDto.Title))
            book.Title = updateBookDto.Title;
        if (!string.IsNullOrEmpty(updateBookDto.Author))
            book.Author = updateBookDto.Author;
        if (!string.IsNullOrEmpty(updateBookDto.ISBN))
            book.ISBN = updateBookDto.ISBN;
        if (!string.IsNullOrEmpty(updateBookDto.Publisher))
            book.Publisher = updateBookDto.Publisher;
        if (updateBookDto.PublishedDate.HasValue)
            book.PublishedDate = updateBookDto.PublishedDate.Value;
        if (!string.IsNullOrEmpty(updateBookDto.Category))
            book.Category = updateBookDto.Category;
        if (updateBookDto.TotalCopies.HasValue)
        {
            var difference = updateBookDto.TotalCopies.Value - book.TotalCopies;
            book.TotalCopies = updateBookDto.TotalCopies.Value;
            book.AvailableCopies += difference; // Adjust available copies
        }
        if (!string.IsNullOrEmpty(updateBookDto.Description))
            book.Description = updateBookDto.Description;

        book.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        var bookDto = _mapper.Map<BookDto>(book);
        
        // Update cache
        var cacheKey = CacheKeys.BookById(id);
        await _cacheService.SetAsync(cacheKey, bookDto, TimeSpan.FromHours(1));
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Updated book with ID {BookId}", id);
        return bookDto;
    }

    public async Task<bool> DeleteBookAsync(int id)
    {
        var book = await _context.Books.FindAsync(id);
        
        if (book == null)
        {
            _logger.LogWarning("Book with ID {BookId} not found for deletion", id);
            return false;
        }

        // Check if book has active loans
        var hasActiveLoans = await _context.Loans.AnyAsync(l => l.BookId == id && l.ReturnDate == null);
        if (hasActiveLoans)
        {
            _logger.LogWarning("Cannot delete book with ID {BookId} - has active loans", id);
            return false;
        }

        _context.Books.Remove(book);
        await _context.SaveChangesAsync();

        // Remove from cache
        var cacheKey = CacheKeys.BookById(id);
        await _cacheService.RemoveAsync(cacheKey);
        
        // Invalidate list caches
        await InvalidateListCaches();
        
        _logger.LogInformation("Deleted book with ID {BookId}", id);
        return true;
    }

    public async Task<IEnumerable<BookDto>> SearchBooksAsync(string searchTerm, int page = 1, int pageSize = 10)
    {
        var query = _context.Books.AsQueryable();
        
        if (!string.IsNullOrEmpty(searchTerm))
        {
            var lowerSearchTerm = searchTerm.ToLower();
            query = query.Where(b => 
                b.Title.ToLower().Contains(lowerSearchTerm) ||
                b.Author.ToLower().Contains(lowerSearchTerm) ||
                b.ISBN.Contains(searchTerm) ||
                b.Category.ToLower().Contains(lowerSearchTerm));
        }

        var books = await query
            .OrderBy(b => b.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var bookDtos = _mapper.Map<IEnumerable<BookDto>>(books);
        
        _logger.LogInformation("Found {Count} books matching search term '{SearchTerm}'", books.Count, searchTerm);
        return bookDtos;
    }

    public async Task<bool> UpdateAvailabilityAsync(int bookId, int change)
    {
        var book = await _context.Books.FindAsync(bookId);
        
        if (book == null)
        {
            _logger.LogWarning("Book with ID {BookId} not found for availability update", bookId);
            return false;
        }

        var newAvailability = book.AvailableCopies + change;
        
        if (newAvailability < 0 || newAvailability > book.TotalCopies)
        {
            _logger.LogWarning("Invalid availability change for book {BookId}. Current: {Current}, Change: {Change}", 
                bookId, book.AvailableCopies, change);
            return false;
        }

        book.AvailableCopies = newAvailability;
        book.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        // Update cache
        var bookDto = _mapper.Map<BookDto>(book);
        var cacheKey = CacheKeys.BookById(bookId);
        await _cacheService.SetAsync(cacheKey, bookDto, TimeSpan.FromHours(1));
        
        _logger.LogInformation("Updated availability for book {BookId}. New availability: {Availability}", 
            bookId, book.AvailableCopies);
        
        return true;
    }

    private async Task InvalidateListCaches()
    {
        // In a real implementation, you might want to use Redis pattern-based deletion
        // For now, this is a placeholder
        await Task.CompletedTask;
    }
}
