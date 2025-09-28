using System.Text.Json;

namespace LibraryManagement.LoanService.Services;

public interface IBookServiceClient
{
    Task<bool> UpdateBookAvailabilityAsync(int bookId, int change);
}

public class BookServiceClient : IBookServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<BookServiceClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public BookServiceClient(HttpClient httpClient, ILogger<BookServiceClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    public async Task<bool> UpdateBookAvailabilityAsync(int bookId, int change)
    {
        try
        {
            var json = JsonSerializer.Serialize(change, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PatchAsync($"/api/books/{bookId}/availability", content);
            
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("Successfully updated availability for book {BookId} with change {Change}", bookId, change);
                return true;
            }
            
            _logger.LogWarning("Failed to update availability for book {BookId}. Status: {StatusCode}", bookId, response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating availability for book {BookId}", bookId);
            return false;
        }
    }
}
