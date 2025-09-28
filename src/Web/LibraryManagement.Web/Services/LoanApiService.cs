using LibraryManagement.Shared.DTOs;
using System.Text.Json;

namespace LibraryManagement.Web.Services;

public interface ILoanApiService
{
    Task<IEnumerable<LoanDto>> GetLoansAsync(LoanSearchDto searchDto);
    Task<LoanDto?> GetLoanByIdAsync(int id);
    Task<IEnumerable<LoanDto>> GetLoansByUserIdAsync(int userId, int page = 1, int pageSize = 10);
    Task<IEnumerable<LoanDto>> GetOverdueLoansAsync(int page = 1, int pageSize = 10);
    Task<LoanDto> CreateLoanAsync(CreateLoanDto createLoanDto);
    Task<LoanDto?> ReturnLoanAsync(int id, ReturnLoanDto returnLoanDto);
    Task<bool> RenewLoanAsync(int id, int additionalDays = 14);
    Task<decimal> CalculateFineAsync(int loanId);
    Task<bool> PayFineAsync(int loanId);
}

public class LoanApiService : ILoanApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<LoanApiService> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public LoanApiService(HttpClient httpClient, ILogger<LoanApiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<IEnumerable<LoanDto>> GetLoansAsync(LoanSearchDto searchDto)
    {
        try
        {
            var queryParams = $"?page={searchDto.Page}&pageSize={searchDto.PageSize}";
            
            if (searchDto.UserId.HasValue)
                queryParams += $"&userId={searchDto.UserId}";
            if (searchDto.BookId.HasValue)
                queryParams += $"&bookId={searchDto.BookId}";
            if (!string.IsNullOrEmpty(searchDto.Status))
                queryParams += $"&status={Uri.EscapeDataString(searchDto.Status)}";
            if (searchDto.FromDate.HasValue)
                queryParams += $"&fromDate={searchDto.FromDate:yyyy-MM-dd}";
            if (searchDto.ToDate.HasValue)
                queryParams += $"&toDate={searchDto.ToDate:yyyy-MM-dd}";
            if (searchDto.IsOverdue.HasValue)
                queryParams += $"&isOverdue={searchDto.IsOverdue}";

            var response = await _httpClient.GetAsync($"/api/loans{queryParams}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<IEnumerable<LoanDto>>(json, _jsonOptions) ?? new List<LoanDto>();
            }
            
            _logger.LogWarning("Failed to get loans. Status: {StatusCode}", response.StatusCode);
            return new List<LoanDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting loans");
            return new List<LoanDto>();
        }
    }

    public async Task<LoanDto?> GetLoanByIdAsync(int id)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/loans/{id}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<LoanDto>(json, _jsonOptions);
            }
            
            _logger.LogWarning("Failed to get loan {LoanId}. Status: {StatusCode}", id, response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting loan {LoanId}", id);
            return null;
        }
    }

    public async Task<IEnumerable<LoanDto>> GetLoansByUserIdAsync(int userId, int page = 1, int pageSize = 10)
    {
        try
        {
            var queryParams = $"?page={page}&pageSize={pageSize}";
            var response = await _httpClient.GetAsync($"/api/loans/user/{userId}{queryParams}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<IEnumerable<LoanDto>>(json, _jsonOptions) ?? new List<LoanDto>();
            }
            
            _logger.LogWarning("Failed to get loans for user {UserId}. Status: {StatusCode}", userId, response.StatusCode);
            return new List<LoanDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting loans for user {UserId}", userId);
            return new List<LoanDto>();
        }
    }

    public async Task<IEnumerable<LoanDto>> GetOverdueLoansAsync(int page = 1, int pageSize = 10)
    {
        try
        {
            var queryParams = $"?page={page}&pageSize={pageSize}";
            var response = await _httpClient.GetAsync($"/api/loans/overdue{queryParams}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<IEnumerable<LoanDto>>(json, _jsonOptions) ?? new List<LoanDto>();
            }
            
            _logger.LogWarning("Failed to get overdue loans. Status: {StatusCode}", response.StatusCode);
            return new List<LoanDto>();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting overdue loans");
            return new List<LoanDto>();
        }
    }

    public async Task<LoanDto> CreateLoanAsync(CreateLoanDto createLoanDto)
    {
        try
        {
            var json = JsonSerializer.Serialize(createLoanDto, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PostAsync("/api/loans", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<LoanDto>(responseJson, _jsonOptions)!;
            }
            
            throw new HttpRequestException($"Failed to create loan. Status: {response.StatusCode}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating loan");
            throw;
        }
    }

    public async Task<LoanDto?> ReturnLoanAsync(int id, ReturnLoanDto returnLoanDto)
    {
        try
        {
            var json = JsonSerializer.Serialize(returnLoanDto, _jsonOptions);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            
            var response = await _httpClient.PatchAsync($"/api/loans/{id}/return", content);
            
            if (response.IsSuccessStatusCode)
            {
                var responseJson = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<LoanDto>(responseJson, _jsonOptions);
            }
            
            _logger.LogWarning("Failed to return loan {LoanId}. Status: {StatusCode}", id, response.StatusCode);
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error returning loan {LoanId}", id);
            throw;
        }
    }

    public async Task<bool> RenewLoanAsync(int id, int additionalDays = 14)
    {
        try
        {
            var response = await _httpClient.PatchAsync($"/api/loans/{id}/renew?additionalDays={additionalDays}", null);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error renewing loan {LoanId}", id);
            return false;
        }
    }

    public async Task<decimal> CalculateFineAsync(int loanId)
    {
        try
        {
            var response = await _httpClient.GetAsync($"/api/loans/{loanId}/fine");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<decimal>(json, _jsonOptions);
            }
            
            _logger.LogWarning("Failed to calculate fine for loan {LoanId}. Status: {StatusCode}", loanId, response.StatusCode);
            return 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating fine for loan {LoanId}", loanId);
            return 0;
        }
    }

    public async Task<bool> PayFineAsync(int loanId)
    {
        try
        {
            var response = await _httpClient.PatchAsync($"/api/loans/{loanId}/pay-fine", null);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error paying fine for loan {LoanId}", loanId);
            return false;
        }
    }
}
