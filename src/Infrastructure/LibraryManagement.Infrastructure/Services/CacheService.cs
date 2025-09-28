using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace LibraryManagement.Infrastructure.Services;

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);
}

public class CacheService : ICacheService
{
    private readonly IDistributedCache _distributedCache;
    private readonly JsonSerializerOptions _jsonOptions;

    public CacheService(IDistributedCache distributedCache)
    {
        _distributedCache = distributedCache;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        var cachedValue = await _distributedCache.GetStringAsync(key, cancellationToken);
        
        if (string.IsNullOrEmpty(cachedValue))
            return default;

        try
        {
            return JsonSerializer.Deserialize<T>(cachedValue, _jsonOptions);
        }
        catch (JsonException)
        {
            // If deserialization fails, remove the corrupted cache entry
            await _distributedCache.RemoveAsync(key, cancellationToken);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default)
    {
        var serializedValue = JsonSerializer.Serialize(value, _jsonOptions);
        
        var options = new DistributedCacheEntryOptions();
        if (expiry.HasValue)
        {
            options.SetAbsoluteExpiration(expiry.Value);
        }
        else
        {
            // Default expiry of 30 minutes
            options.SetAbsoluteExpiration(TimeSpan.FromMinutes(30));
        }

        await _distributedCache.SetStringAsync(key, serializedValue, options, cancellationToken);
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        await _distributedCache.RemoveAsync(key, cancellationToken);
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        // Note: This is a simplified implementation. 
        // In production, you might want to use Redis-specific commands for pattern-based deletion
        // For now, this is a placeholder that would need Redis-specific implementation
        await Task.CompletedTask;
    }
}

public static class CacheKeys
{
    public const string BookPrefix = "book:";
    public const string UserPrefix = "user:";
    public const string LoanPrefix = "loan:";
    public const string BooksListPrefix = "books:list:";
    public const string UsersListPrefix = "users:list:";
    public const string LoansListPrefix = "loans:list:";
    
    public static string BookById(int id) => $"{BookPrefix}{id}";
    public static string UserById(int id) => $"{UserPrefix}{id}";
    public static string LoanById(int id) => $"{LoanPrefix}{id}";
    public static string BooksList(int page, int pageSize, string? category = null) => 
        $"{BooksListPrefix}page:{page}:size:{pageSize}:category:{category ?? "all"}";
    public static string UsersList(int page, int pageSize) => 
        $"{UsersListPrefix}page:{page}:size:{pageSize}";
    public static string LoansList(int page, int pageSize, string? status = null) => 
        $"{LoansListPrefix}page:{page}:size:{pageSize}:status:{status ?? "all"}";
}
