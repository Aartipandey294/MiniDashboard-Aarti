using MiniDashboard.Api.Repositories;
using MiniDashboard.Shared.Models;

namespace MiniDashboard.Api.Services;

/// <summary>
/// Implements business logic for Item operations including sorting.
/// Delegates data access to the injected <see cref="IItemRepository"/>.
/// </summary>
public class ItemService : IItemService
{
    private readonly IItemRepository _repository;
    private readonly ILogger<ItemService> _logger;

    public ItemService(IItemRepository repository, ILogger<ItemService> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<IEnumerable<Item>> GetAllItemsAsync(
        string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving all items. SortBy: {SortBy}, Descending: {Descending}", sortBy, descending);

        var items = await _repository.GetAllAsync(cancellationToken);
        return ApplySorting(items, sortBy, descending);
    }

    public async Task<Item?> GetItemByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Retrieving item with ID: {Id}", id);

        var item = await _repository.GetByIdAsync(id, cancellationToken);
        if (item is null)
        {
            _logger.LogWarning("Item with ID {Id} not found", id);
        }

        return item;
    }

    public async Task<IEnumerable<Item>> SearchItemsAsync(
        string query, string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            _logger.LogWarning("Empty search query received, returning all items");
            return await GetAllItemsAsync(sortBy, descending, cancellationToken);
        }

        _logger.LogInformation("Searching items with query: {Query}", query);

        var items = await _repository.SearchAsync(query, cancellationToken);
        return ApplySorting(items, sortBy, descending);
    }

    public async Task<Item> CreateItemAsync(Item item, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new item: {Name}", item.Name);

        var created = await _repository.AddAsync(item, cancellationToken);

        _logger.LogInformation("Item created successfully with ID: {Id}", created.Id);
        return created;
    }

    public async Task<Item?> UpdateItemAsync(int id, Item item, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating item with ID: {Id}", id);

        var updated = await _repository.UpdateAsync(id, item, cancellationToken);
        if (updated is null)
        {
            _logger.LogWarning("Cannot update item with ID {Id}: not found", id);
        }

        return updated;
    }

    public async Task<bool> DeleteItemAsync(int id, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting item with ID: {Id}", id);

        var result = await _repository.DeleteAsync(id, cancellationToken);
        if (!result)
        {
            _logger.LogWarning("Cannot delete item with ID {Id}: not found", id);
        }

        return result;
    }

    /// <summary>
    /// Applies sorting to a collection of items based on the specified property.
    /// Supported sort fields: name, category, price, quantity, createdat.
    /// </summary>
    private static IEnumerable<Item> ApplySorting(IEnumerable<Item> items, string? sortBy, bool descending)
    {
        if (string.IsNullOrWhiteSpace(sortBy)) return items;

        var sorted = sortBy.ToLowerInvariant() switch
        {
            "name" => descending ? items.OrderByDescending(i => i.Name) : items.OrderBy(i => i.Name),
            "category" => descending ? items.OrderByDescending(i => i.Category) : items.OrderBy(i => i.Category),
            "price" => descending ? items.OrderByDescending(i => i.Price) : items.OrderBy(i => i.Price),
            "quantity" => descending ? items.OrderByDescending(i => i.Quantity) : items.OrderBy(i => i.Quantity),
            "createdat" => descending ? items.OrderByDescending(i => i.CreatedAt) : items.OrderBy(i => i.CreatedAt),
            _ => items
        };

        return sorted.ToList();
    }
}
