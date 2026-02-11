using MiniDashboard.Shared.Models;

namespace MiniDashboard.Shared.Services;

/// <summary>
/// Abstracts HTTP communication with the MiniDashboard API.
/// Enables mocking in ViewModel unit tests.
/// </summary>
public interface IItemApiService
{
    Task<IEnumerable<Item>> GetAllAsync(string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default);
    Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Item>> SearchAsync(string query, string? sortBy = null, bool descending = false, CancellationToken cancellationToken = default);
    Task<Item> CreateAsync(Item item, CancellationToken cancellationToken = default);
    Task<Item?> UpdateAsync(int id, Item item, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
