using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using MiniDashboard.Api.Controllers;
using MiniDashboard.Api.Services;
using MiniDashboard.Shared.Models;
using Moq;
using Xunit;

namespace MiniDashboard.Tests.Controllers;

/// <summary>
/// Unit tests for <see cref="ItemsController"/>.
/// Uses Moq to mock the IItemService dependency.
/// Validates HTTP status codes and response shapes.
/// </summary>
public class ItemsControllerTests
{
    private readonly Mock<IItemService> _mockService;
    private readonly Mock<ILogger<ItemsController>> _mockLogger;
    private readonly ItemsController _controller;

    public ItemsControllerTests()
    {
        _mockService = new Mock<IItemService>();
        _mockLogger = new Mock<ILogger<ItemsController>>();
        _controller = new ItemsController(_mockService.Object, _mockLogger.Object);
    }

    #region GET /api/items

    [Fact]
    public async Task GetAll_ReturnsOkResult_WithListOfItems()
    {
        // Arrange
        var items = new List<Item>
        {
            CreateTestItem(1, "Item 1"),
            CreateTestItem(2, "Item 2")
        };
        _mockService.Setup(s => s.GetAllItemsAsync(null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        // Act
        var result = await _controller.GetAll();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedItems = okResult.Value.Should().BeAssignableTo<IEnumerable<Item>>().Subject;
        returnedItems.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAll_WithSortParameters_DelegatesToService()
    {
        // Arrange
        _mockService.Setup(s => s.GetAllItemsAsync("name", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _controller.GetAll(sortBy: "name", descending: true);

        // Assert
        _mockService.Verify(s => s.GetAllItemsAsync("name", true, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetAll_EmptyList_ReturnsOkWithEmptyCollection()
    {
        // Arrange
        _mockService.Setup(s => s.GetAllItemsAsync(null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        var result = await _controller.GetAll();

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedItems = okResult.Value.Should().BeAssignableTo<IEnumerable<Item>>().Subject;
        returnedItems.Should().BeEmpty();
    }

    #endregion

    #region GET /api/items/{id}

    [Fact]
    public async Task GetById_ExistingItem_ReturnsOkWithItem()
    {
        // Arrange
        var item = CreateTestItem(1, "Test Item");
        _mockService.Setup(s => s.GetItemByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(item);

        // Act
        var result = await _controller.GetById(1);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedItem = okResult.Value.Should().BeOfType<Item>().Subject;
        returnedItem.Name.Should().Be("Test Item");
        returnedItem.Id.Should().Be(1);
    }

    [Fact]
    public async Task GetById_NonExistingItem_ReturnsNotFound()
    {
        // Arrange
        _mockService.Setup(s => s.GetItemByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item?)null);

        // Act
        var result = await _controller.GetById(999);

        // Assert
        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    #endregion

    #region GET /api/items/search

    [Fact]
    public async Task Search_WithValidQuery_ReturnsOkWithMatchingItems()
    {
        // Arrange
        var items = new List<Item> { CreateTestItem(1, "Keyboard") };
        _mockService.Setup(s => s.SearchItemsAsync("key", null, false, It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        // Act
        var result = await _controller.Search("key");

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedItems = okResult.Value.Should().BeAssignableTo<IEnumerable<Item>>().Subject;
        returnedItems.Should().ContainSingle();
    }

    [Fact]
    public async Task Search_WithEmptyQuery_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.Search("");

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Search_WithNullQuery_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.Search(null);

        // Assert
        result.Result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Search_WithSortParameters_DelegatesToService()
    {
        // Arrange
        _mockService.Setup(s => s.SearchItemsAsync("test", "price", true, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _controller.Search("test", sortBy: "price", descending: true);

        // Assert
        _mockService.Verify(
            s => s.SearchItemsAsync("test", "price", true, It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region POST /api/items

    [Fact]
    public async Task Create_ValidItem_ReturnsCreatedAtActionWith201()
    {
        // Arrange
        var newItem = CreateTestItem(0, "New Item");
        var createdItem = CreateTestItem(10, "New Item");

        _mockService.Setup(s => s.CreateItemAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdItem);

        // Act
        var result = await _controller.Create(newItem);

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.StatusCode.Should().Be(201);

        var returnedItem = createdResult.Value.Should().BeOfType<Item>().Subject;
        returnedItem.Id.Should().Be(10);
        returnedItem.Name.Should().Be("New Item");
    }

    [Fact]
    public async Task Create_ValidItem_ReturnsLocationHeader()
    {
        // Arrange
        var createdItem = CreateTestItem(5, "Located Item");
        _mockService.Setup(s => s.CreateItemAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(createdItem);

        // Act
        var result = await _controller.Create(CreateTestItem(0, "Located Item"));

        // Assert
        var createdResult = result.Result.Should().BeOfType<CreatedAtActionResult>().Subject;
        createdResult.ActionName.Should().Be(nameof(ItemsController.GetById));
        createdResult.RouteValues.Should().ContainKey("id").WhoseValue.Should().Be(5);
    }

    #endregion

    #region PUT /api/items/{id}

    [Fact]
    public async Task Update_ExistingItem_ReturnsOkWithUpdatedItem()
    {
        // Arrange
        var updatedItem = CreateTestItem(1, "Updated Item");
        _mockService.Setup(s => s.UpdateItemAsync(1, It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(updatedItem);

        // Act
        var result = await _controller.Update(1, updatedItem);

        // Assert
        var okResult = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var returnedItem = okResult.Value.Should().BeOfType<Item>().Subject;
        returnedItem.Name.Should().Be("Updated Item");
    }

    [Fact]
    public async Task Update_NonExistingItem_ReturnsNotFound()
    {
        // Arrange
        _mockService.Setup(s => s.UpdateItemAsync(999, It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Item?)null);

        // Act
        var result = await _controller.Update(999, CreateTestItem(999, "Does Not Exist"));

        // Assert
        result.Result.Should().BeOfType<NotFoundObjectResult>();
    }

    #endregion

    #region DELETE /api/items/{id}

    [Fact]
    public async Task Delete_ExistingItem_ReturnsNoContent204()
    {
        // Arrange
        _mockService.Setup(s => s.DeleteItemAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _controller.Delete(1);

        // Assert
        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_NonExistingItem_ReturnsNotFound()
    {
        // Arrange
        _mockService.Setup(s => s.DeleteItemAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Delete(999);

        // Assert
        result.Should().BeOfType<NotFoundObjectResult>();
    }

    #endregion

    #region Helpers

    private static Item CreateTestItem(int id, string name) => new()
    {
        Id = id,
        Name = name,
        Description = $"Description for {name}",
        Category = "TestCategory",
        Price = 29.99m,
        Quantity = 10,
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };

    #endregion
}
