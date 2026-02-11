using MiniDashboard.Shared.Models;

namespace MiniDashboard.Api.Services;

/// <summary>
/// Defines business logic operations for Item management.
/// Sits between controllers and repositories in the layered architecture.
/// </summary>
public interface IItemService
{
    Task<IEnumerable<Item>> GetAllItemsAsync(string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default);
    Task<Item?> GetItemByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Item>> SearchItemsAsync(string query, string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default);
    Task<Item> CreateItemAsync(Item item, CancellationToken cancellationToken = default);
    Task<Item?> UpdateItemAsync(int id, Item item, CancellationToken cancellationToken = default);
    Task<bool> DeleteItemAsync(int id, CancellationToken cancellationToken = default);
}
