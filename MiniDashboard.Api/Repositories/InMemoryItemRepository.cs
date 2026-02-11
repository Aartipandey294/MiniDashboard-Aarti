using MiniDashboard.Shared.Models;

namespace MiniDashboard.Api.Repositories;

/// <summary>
/// Thread-safe in-memory implementation of <see cref="IItemRepository"/>.
/// Uses a concurrent lock to ensure data consistency under concurrent access.
/// Seeded with sample data for demonstration purposes.
/// </summary>
public class InMemoryItemRepository : IItemRepository
{
    private readonly List<Item> _items;
    private readonly SemaphoreSlim _lock = new(1, 1);
    private int _nextId;

    public InMemoryItemRepository()
    {
        _items = SeedData();
        _nextId = _items.Max(i => i.Id) + 1;
    }

    public async Task<IEnumerable<Item>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            // Return a snapshot copy to avoid mutation issues
            return _items.Select(CloneItem).ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Item?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var item = _items.FirstOrDefault(i => i.Id == id);
            return item is not null ? CloneItem(item) : null;
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<IEnumerable<Item>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var lowerQuery = query.ToLowerInvariant();
            return _items
                .Where(i => i.Name.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase)
                         || i.Description.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase)
                         || i.Category.Contains(lowerQuery, StringComparison.OrdinalIgnoreCase))
                .Select(CloneItem)
                .ToList();
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Item> AddAsync(Item item, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            item.Id = _nextId++;
            item.CreatedAt = DateTime.UtcNow;
            item.UpdatedAt = null;
            _items.Add(CloneItem(item));
            return CloneItem(item);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<Item?> UpdateAsync(int id, Item item, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var existing = _items.FirstOrDefault(i => i.Id == id);
            if (existing is null) return null;

            existing.Name = item.Name;
            existing.Description = item.Description;
            existing.Category = item.Category;
            existing.Price = item.Price;
            existing.Quantity = item.Quantity;
            existing.IsActive = item.IsActive;
            existing.UpdatedAt = DateTime.UtcNow;

            return CloneItem(existing);
        }
        finally
        {
            _lock.Release();
        }
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        await _lock.WaitAsync(cancellationToken);
        try
        {
            var item = _items.FirstOrDefault(i => i.Id == id);
            if (item is null) return false;

            _items.Remove(item);
            return true;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>
    /// Creates a deep copy of an item to prevent external mutation of internal state.
    /// </summary>
    private static Item CloneItem(Item source) => new()
    {
        Id = source.Id,
        Name = source.Name,
        Description = source.Description,
        Category = source.Category,
        Price = source.Price,
        Quantity = source.Quantity,
        IsActive = source.IsActive,
        CreatedAt = source.CreatedAt,
        UpdatedAt = source.UpdatedAt
    };

    /// <summary>
    /// Provides initial seed data for demonstration purposes.
    /// </summary>
    private static List<Item> SeedData() =>
    [
        new() { Id = 1, Name = "Wireless Keyboard", Description = "Bluetooth mechanical keyboard with RGB lighting", Category = "Electronics", Price = 89.99m, Quantity = 150, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-30) },
        new() { Id = 2, Name = "Ergonomic Mouse", Description = "Vertical ergonomic mouse for reduced wrist strain", Category = "Electronics", Price = 49.99m, Quantity = 200, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-25) },
        new() { Id = 3, Name = "Standing Desk", Description = "Electric height-adjustable standing desk, 160cm wide", Category = "Furniture", Price = 599.00m, Quantity = 35, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-20) },
        new() { Id = 4, Name = "Monitor Arm", Description = "Dual monitor arm with cable management", Category = "Furniture", Price = 129.95m, Quantity = 80, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-15) },
        new() { Id = 5, Name = "USB-C Hub", Description = "7-in-1 USB-C hub with HDMI, ethernet, and SD card reader", Category = "Electronics", Price = 59.99m, Quantity = 300, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-10) },
        new() { Id = 6, Name = "Webcam HD", Description = "1080p webcam with autofocus and noise-cancelling microphone", Category = "Electronics", Price = 79.00m, Quantity = 120, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-8) },
        new() { Id = 7, Name = "Desk Lamp", Description = "LED desk lamp with adjustable colour temperature", Category = "Furniture", Price = 45.50m, Quantity = 95, IsActive = false, CreatedAt = DateTime.UtcNow.AddDays(-5) },
        new() { Id = 8, Name = "Laptop Stand", Description = "Aluminium laptop stand with ventilation holes", Category = "Accessories", Price = 39.99m, Quantity = 250, IsActive = true, CreatedAt = DateTime.UtcNow.AddDays(-3) },
    ];
}
