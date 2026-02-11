using System.Net.Http;
using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using MiniDashboard.Shared.Services;
using MiniDashboard.Shared.Models;

namespace MiniDashboard.App.Services;

/// <summary>
/// HttpClient-based implementation of <see cref="IItemApiService"/>.
/// Includes in-memory caching for offline support (bonus requirement).
/// Uses async/await throughout for responsive UI.
/// </summary>
public class ItemApiService : IItemApiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ItemApiService> _logger;

    // BONUS: Simple in-memory cache for offline mode
    private List<Item>? _cachedItems;
    private DateTime _cacheExpiry = DateTime.MinValue;
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);

    public ItemApiService(HttpClient httpClient, ILogger<ItemApiService> logger)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<Item>> GetAllAsync(
        string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = BuildUrl("api/items", sortBy, descending);
            var items = await _httpClient.GetFromJsonAsync<List<Item>>(url, cancellationToken);

            if (items is not null)
            {
                // Update cache on successful fetch
                _cachedItems = items;
                _cacheExpiry = DateTime.UtcNow.Add(CacheDuration);
            }

            return items ?? Enumerable.Empty<Item>();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "API unreachable. Attempting to serve from cache.");
            return GetFromCacheOrThrow(ex);
        }
    }

    public async Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<Item>($"api/items/{id}", cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "API unreachable fetching item {Id}. Attempting cache lookup.", id);
            return _cachedItems?.FirstOrDefault(i => i.Id == id);
        }
    }

    public async Task<IEnumerable<Item>> SearchAsync(
        string query, string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default)
    {
        try
        {
            var url = $"api/items/search?query={Uri.EscapeDataString(query)}";
            if (!string.IsNullOrWhiteSpace(sortBy))
                url += $"&sortBy={Uri.EscapeDataString(sortBy)}&descending={descending}";

            var items = await _httpClient.GetFromJsonAsync<List<Item>>(url, cancellationToken);
            return items ?? Enumerable.Empty<Item>();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "API unreachable during search. Searching local cache.");

            if (_cachedItems is null) throw;

            var lowerQuery = query.ToLowerInvariant();
            return _cachedItems.Where(i =>
                i.Name.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
                i.Description.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase) ||
                i.Category.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase));
        }
    }

    public async Task<Item> CreateAsync(Item item, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PostAsJsonAsync("api/items", item, cancellationToken);
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<Item>(cancellationToken: cancellationToken);
        InvalidateCache();

        return created ?? throw new InvalidOperationException("Failed to deserialize created item.");
    }

    public async Task<Item?> UpdateAsync(int id, Item item, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.PutAsJsonAsync($"api/items/{id}", item, cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        InvalidateCache();

        return await response.Content.ReadFromJsonAsync<Item>(cancellationToken: cancellationToken);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.DeleteAsync($"api/items/{id}", cancellationToken);

        if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            return false;

        response.EnsureSuccessStatusCode();
        InvalidateCache();

        return true;
    }

    private static string BuildUrl(string baseUrl, string? sortBy, bool descending)
    {
        if (string.IsNullOrWhiteSpace(sortBy)) return baseUrl;
        return $"{baseUrl}?sortBy={Uri.EscapeDataString(sortBy)}&descending={descending}";
    }

    private IEnumerable<Item> GetFromCacheOrThrow(Exception innerException)
    {
        if (_cachedItems is not null && DateTime.UtcNow < _cacheExpiry)
        {
            _logger.LogInformation("Serving {Count} items from cache (expires {Expiry})", _cachedItems.Count, _cacheExpiry);
            return _cachedItems;
        }

        throw new InvalidOperationException(
            "API is unreachable and no cached data is available. Please ensure the API is running.", innerException);
    }

    private void InvalidateCache()
    {
        _cachedItems = null;
        _cacheExpiry = DateTime.MinValue;
    }
}
