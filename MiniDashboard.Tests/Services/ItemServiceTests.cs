using FluentAssertions;
using Microsoft.Extensions.Logging;
using MiniDashboard.Api.Repositories;
using MiniDashboard.Api.Services;
using MiniDashboard.Shared.Models;
using Moq;
using Xunit;

namespace MiniDashboard.Tests.Services;

/// <summary>
/// Unit tests for <see cref="ItemService"/>.
/// Validates business logic including sorting, delegation to repository,
/// and edge case handling. Uses Moq to mock <see cref="IItemRepository"/>.
/// </summary>
public class ItemServiceTests
{
    private readonly Mock<IItemRepository> _mockRepo;
    private readonly Mock<ILogger<ItemService>> _mockLogger;
    private readonly ItemService _service;

    public ItemServiceTests()
    {
        _mockRepo = new Mock<IItemRepository>();
        _mockLogger = new Mock<ILogger<ItemService>>();
        _service = new ItemService(_mockRepo.Object, _mockLogger.Object);
    }

    #region GetAllItemsAsync

    [Fact]
    public async Task GetAllItemsAsync_ReturnsAllItems()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Alpha", Price = 50m },
            new() { Id = 2, Name = "Beta", Price = 30m }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = await _service.GetAllItemsAsync();

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAllItemsAsync_SortByName_ReturnsSortedAscending()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Zebra", Price = 10m },
            new() { Id = 2, Name = "Apple", Price = 20m },
            new() { Id = 3, Name = "Mango", Price = 15m }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = (await _service.GetAllItemsAsync("name", false)).ToList();

        // Assert
        result[0].Name.Should().Be("Apple");
        result[1].Name.Should().Be("Mango");
        result[2].Name.Should().Be("Zebra");
    }

    [Fact]
    public async Task GetAllItemsAsync_SortByPriceDescending_ReturnsSortedDescending()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Cheap", Price = 10m },
            new() { Id = 2, Name = "Expensive", Price = 100m },
            new() { Id = 3, Name = "Medium", Price = 50m }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = (await _service.GetAllItemsAsync("price", true)).ToList();

        // Assert
        result[0].Price.Should().Be(100m);
        result[1].Price.Should().Be(50m);
        result[2].Price.Should().Be(10m);
    }

    [Fact]
    public async Task GetAllItemsAsync_InvalidSortField_ReturnsUnsorted()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "First" },
            new() { Id = 2, Name = "Second" }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = (await _service.GetAllItemsAsync("invalidfield", false)).ToList();

        // Assert
        result.Should().HaveCount(2);
        result[0].Name.Should().Be("First"); // Order preserved
    }

    #endregion

    #region GetItemByIdAsync

    [Fact]
    public async Task GetItemByIdAsync_ExistingId_ReturnsItem()
    {
        // Arrange
        var item = new Item { Id = 1, Name = "Found" };
        _mockRepo.Setup(r => r.GetByIdAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(item);

        // Act
        var result = await _service.GetItemByIdAsync(1);

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Found");
    }

    [Fact]
    public async Task GetItemByIdAsync_NonExistingId_ReturnsNull()
    {
        // Arrange
        _mockRepo.Setup(r => r.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item?)null);

        // Act
        var result = await _service.GetItemByIdAsync(999);

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region SearchItemsAsync

    [Fact]
    public async Task SearchItemsAsync_ValidQuery_ReturnsMatchingItems()
    {
        // Arrange
        var items = new List<Item> { new() { Id = 1, Name = "Keyboard" } };
        _mockRepo.Setup(r => r.SearchAsync("key", It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = await _service.SearchItemsAsync("key");

        // Assert
        result.Should().ContainSingle();
    }

    [Fact]
    public async Task SearchItemsAsync_EmptyQuery_ReturnsAllItems()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Item 1" },
            new() { Id = 2, Name = "Item 2" }
        };
        _mockRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = await _service.SearchItemsAsync("");

        // Assert
        result.Should().HaveCount(2);
    }

    [Fact]
    public async Task SearchItemsAsync_WithSort_ReturnsSortedResults()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Zebra Widget", Price = 10m },
            new() { Id = 2, Name = "Alpha Widget", Price = 20m }
        };
        _mockRepo.Setup(r => r.SearchAsync("widget", It.IsAny<CancellationToken>())).ReturnsAsync(items);

        // Act
        var result = (await _service.SearchItemsAsync("widget", "name")).ToList();

        // Assert
        result[0].Name.Should().Be("Alpha Widget");
        result[1].Name.Should().Be("Zebra Widget");
    }

    #endregion

    #region CreateItemAsync

    [Fact]
    public async Task CreateItemAsync_ValidItem_DelegatesToRepository()
    {
        // Arrange
        var item = new Item { Name = "New Item" };
        var created = new Item { Id = 1, Name = "New Item" };
        _mockRepo.Setup(r => r.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(created);

        // Act
        var result = await _service.CreateItemAsync(item);

        // Assert
        result.Id.Should().Be(1);
        _mockRepo.Verify(r => r.AddAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region UpdateItemAsync

    [Fact]
    public async Task UpdateItemAsync_ExistingItem_ReturnsUpdatedItem()
    {
        // Arrange
        var updated = new Item { Id = 1, Name = "Updated" };
        _mockRepo.Setup(r => r.UpdateAsync(1, It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updated);

        // Act
        var result = await _service.UpdateItemAsync(1, new Item { Name = "Updated" });

        // Assert
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated");
    }

    [Fact]
    public async Task UpdateItemAsync_NonExistingItem_ReturnsNull()
    {
        // Arrange
        _mockRepo.Setup(r => r.UpdateAsync(999, It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item?)null);

        // Act
        var result = await _service.UpdateItemAsync(999, new Item());

        // Assert
        result.Should().BeNull();
    }

    #endregion

    #region DeleteItemAsync

    [Fact]
    public async Task DeleteItemAsync_ExistingItem_ReturnsTrue()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(1, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        var result = await _service.DeleteItemAsync(1);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteItemAsync_NonExistingItem_ReturnsFalse()
    {
        // Arrange
        _mockRepo.Setup(r => r.DeleteAsync(999, It.IsAny<CancellationToken>())).ReturnsAsync(false);

        // Act
        var result = await _service.DeleteItemAsync(999);

        // Assert
        result.Should().BeFalse();
    }

    #endregion

    #region Constructor validation

    [Fact]
    public void Constructor_NullRepository_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new ItemService(null!, _mockLogger.Object);
        act.Should().Throw<ArgumentNullException>().WithParameterName("repository");
    }

    [Fact]
    public void Constructor_NullLogger_ThrowsArgumentNullException()
    {
        // Act & Assert
        var act = () => new ItemService(_mockRepo.Object, null!);
        act.Should().Throw<ArgumentNullException>().WithParameterName("logger");
    }

    #endregion
}
