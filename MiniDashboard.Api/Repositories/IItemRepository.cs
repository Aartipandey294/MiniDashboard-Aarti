using MiniDashboard.Shared.Models;

namespace MiniDashboard.Api.Repositories;

/// <summary>
/// Abstracts data access operations for Item entities.
/// Enables testability through dependency injection and mock implementations.
/// </summary>
public interface IItemRepository
{
    Task<IEnumerable<Item>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Item>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<Item> AddAsync(Item item, CancellationToken cancellationToken = default);
    Task<Item?> UpdateAsync(int id, Item item, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
