using LibraryManagement.Shared.DTOs;
using System.Text.Json;

namespace LibraryManagement.AdminDashboard.Services;

public interface IBookApiService
{
    Task<IEnumerable<BookDto>> GetBooksAsync(int page = 1, int pageSize = 50);
    Task<BookDto?> GetBookByIdAsync(int id);
    Task<IEnumerable<BookDto>> SearchBooksAsync(string searchTerm, int page = 1, int pageSize = 50);
    Task<BookDto> CreateBookAsync(CreateBookDto createBookDto);
    Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto);
    Task<bool> DeleteBookAsync(int id);
}

public class BookApiService : IBookApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BookApiService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public BookApiService(HttpClient httpClient, ILogger<BookApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<IEnumerable<BookDto>> GetBooksAsync(int page = 1, int pageSize = 50)
    {
        try
        {
            var queryParams = $"?page={page}&pageSize={pageSize}";
            var response = await _httpClient.GetAsync($"/api/books{queryParams}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<IEnumerable<BookDto>>(json, _jsonOptions) ?? new List<BookDto>();
            }
            
            _logger.LogWarning("Failed to get books. Status: {StatusCode}", response.StatusCode);
            return new List<BookDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting books");
            return new List<BookDto>();
        }
    }

    public async Task<BookDto?> GetBookByIdAsync(int id)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/books/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<BookDto>(json, _jsonOptions);
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting book {BookId}", id);
            return null;
        }
    }

    public async Task<IEnumerable<BookDto>> SearchBooksAsync(string searchTerm, int page = 1, int pageSize = 50)
    {
        try
        {
            var queryParams = $"?searchTerm={Uri.EscapeDataString(searchTerm)}&page={page}&pageSize={pageSize}";
            var response = await _httpClient.GetAsync($"/api/books/search{queryParams}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<IEnumerable<BookDto>>(json, _jsonOptions) ?? new List<BookDto>();
            }
            
            return new List<BookDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching books");
            return new List<BookDto>();
        }
    }

    public async Task<BookDto> CreateBookAsync(CreateBookDto createBookDto)
    {
        var json = JsonSerializer.Serialize(createBookDto, _jsonOptions);
        var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        
        var response = await _httpClient.PostAsync("/api/books", content);
        response.EnsureSuccessStatusCode();
        
        var responseJson = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<BookDto>(responseJson, _jsonOptions)!;
    }

    public async Task<BookDto?> UpdateBookAsync(int id, UpdateBookDto updateBookDto)
    {
        try
        {
            var json = JsonSerializer.Serialize(updateBookDto, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PutAsync($"/api/books/{id}", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<BookDto>(responseJson, _jsonOptions);
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating book {BookId}", id);
            return null;
        }
    }

    public async Task<bool> DeleteBookAsync(int id)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"/api/books/{id}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting book {BookId}", id);
            return false;
        }
    }
}
