using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MiniDashboard.Shared.Models;
using Xunit;

namespace MiniDashboard.IntegrationTests;

/// <summary>
/// Integration tests for the Items API endpoints.
/// Tests the full HTTP pipeline including routing, serialization,
/// validation, and response codes using <see cref="WebApplicationFactory"/>.
/// </summary>
public class ItemsApiIntegrationTests : IClassFixture<MiniDashboardApiFactory>
{
    private readonly HttpClient _client;

    public ItemsApiIntegrationTests(MiniDashboardApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    #region GET /api/items

    [Fact]
    public async Task GetAll_ReturnsOk_WithSeededItems()
    {
        // Act
        var response = await _client.GetAsync("/api/items");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<Item>>();
        items.Should().NotBeNull();
        items!.Count.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task GetAll_WithSortByName_ReturnsItemsSortedByName()
    {
        // Act
        var response = await _client.GetAsync("/api/items?sortBy=name");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<Item>>();
        items.Should().NotBeNull();
        items!.Count.Should().BeGreaterThan(1);

        // Verify items are in ascending name order
        for (int i = 1; i < items.Count; i++)
        {
            string.Compare(items[i - 1].Name, items[i].Name, StringComparison.OrdinalIgnoreCase)
                            .Should().BeLessThanOrEqualTo(0,
                    because: $"'{items[i - 1].Name}' should come before or equal to '{items[i].Name}'");
        }
    }

    [Fact]
    public async Task GetAll_WithSortByPriceDescending_ReturnsItemsSortedDescending()
    {
        // Act
        var response = await _client.GetAsync("/api/items?sortBy=price&descending=true");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<Item>>();
        items.Should().NotBeNull();
        items!.Count.Should().BeGreaterThan(1);

        // Verify items are in descending price order
        for (int i = 1; i < items.Count; i++)
        {
            items[i - 1].Price.Should().BeGreaterThanOrEqualTo(items[i].Price,
                because: $"item at index {i - 1} (price {items[i - 1].Price}) should be >= item at index {i} (price {items[i].Price})");
        }
    }

    #endregion

    #region GET /api/items/{id}

    [Fact]
    public async Task GetById_ExistingItem_ReturnsOkWithItem()
    {
        // Act
        var response = await _client.GetAsync("/api/items/1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var item = await response.Content.ReadFromJsonAsync<Item>();
        item.Should().NotBeNull();
        item!.Id.Should().Be(1);
    }

    [Fact]
    public async Task GetById_NonExistingItem_ReturnsNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/items/9999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region GET /api/items/search

    [Fact]
    public async Task Search_WithMatchingQuery_ReturnsMatchingItems()
    {
        // Act — searching for "keyboard" which exists in seed data
        var response = await _client.GetAsync("/api/items/search?query=keyboard");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<Item>>();
        items.Should().NotBeNull();
        items!.Should().Contain(i => i.Name.Contains("Keyboard", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Search_WithNoMatchingQuery_ReturnsEmptyList()
    {
        // Act
        var response = await _client.GetAsync("/api/items/search?query=zzzznonexistent");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var items = await response.Content.ReadFromJsonAsync<List<Item>>();
        items.Should().NotBeNull();
        items!.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_WithEmptyQuery_ReturnsBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/api/items/search?query=");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Search_WithMissingQueryParam_ReturnsBadRequest()
    {
        // Act
        var response = await _client.GetAsync("/api/items/search");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region POST /api/items

    [Fact]
    public async Task Create_ValidItem_ReturnsCreated201()
    {
        // Arrange
        var newItem = new Item
        {
            Name = "Integration Test Item",
            Description = "Created during integration test",
            Category = "Testing",
            Price = 42.00m,
            Quantity = 10,
            IsActive = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/items", newItem);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var created = await response.Content.ReadFromJsonAsync<Item>();
        created.Should().NotBeNull();
        created!.Id.Should().BeGreaterThan(0);
        created.Name.Should().Be("Integration Test Item");
    }

    [Fact]
    public async Task Create_ItemWithoutName_ReturnsBadRequest()
    {
        // Arrange
        var invalidItem = new Item
        {
            Name = "",  // Required field missing
            Category = "Testing",
            Price = 10m
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/items", invalidItem);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_VerifyItemIsRetrievable()
    {
        // Arrange
        var newItem = new Item
        {
            Name = "Retrievable Item",
            Description = "Should be retrievable after creation",
            Category = "Testing",
            Price = 15.00m,
            Quantity = 1,
            IsActive = true
        };

        // Act — Create
        var createResponse = await _client.PostAsJsonAsync("/api/items", newItem);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        // Act — Retrieve
        var getResponse = await _client.GetAsync($"/api/items/{created!.Id}");
        var retrieved = await getResponse.Content.ReadFromJsonAsync<Item>();

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.Name.Should().Be("Retrievable Item");
    }

    #endregion

    #region PUT /api/items/{id}

    [Fact]
    public async Task Update_ExistingItem_ReturnsOkWithUpdatedData()
    {
        // Arrange — Create an item first
        var original = new Item
        {
            Name = "Original Name",
            Description = "Original",
            Category = "Testing",
            Price = 20.00m,
            Quantity = 5,
            IsActive = true
        };
        var createResponse = await _client.PostAsJsonAsync("/api/items", original);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        // Arrange — Update data
        var updated = new Item
        {
            Name = "Updated Name",
            Description = "Updated description",
            Category = "Updated Category",
            Price = 35.00m,
            Quantity = 15,
            IsActive = false
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/items/{created!.Id}", updated);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<Item>();
        result.Should().NotBeNull();
        result!.Name.Should().Be("Updated Name");
        result.Price.Should().Be(35.00m);
        result.IsActive.Should().BeFalse();
        result.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_NonExistingItem_ReturnsNotFound()
    {
        // Arrange
        var item = new Item
        {
            Name = "Ghost",
            Category = "Testing",
            Price = 10m
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/items/99999", item);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region DELETE /api/items/{id}

    [Fact]
    public async Task Delete_ExistingItem_ReturnsNoContent204()
    {
        // Arrange — Create an item first
        var item = new Item
        {
            Name = "To Be Deleted",
            Description = "Temporary",
            Category = "Testing",
            Price = 5.00m,
            Quantity = 1,
            IsActive = true
        };
        var createResponse = await _client.PostAsJsonAsync("/api/items", item);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        // Act
        var response = await _client.DeleteAsync($"/api/items/{created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_VerifyItemIsGoneAfterDeletion()
    {
        // Arrange — Create and delete an item
        var item = new Item
        {
            Name = "Gone Item",
            Category = "Testing",
            Price = 1.00m
        };
        var createResponse = await _client.PostAsJsonAsync("/api/items", item);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        await _client.DeleteAsync($"/api/items/{created!.Id}");

        // Act — Try to retrieve the deleted item
        var getResponse = await _client.GetAsync($"/api/items/{created.Id}");

        // Assert
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_NonExistingItem_ReturnsNotFound()
    {
        // Act
        var response = await _client.DeleteAsync("/api/items/99999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_SameItemTwice_SecondReturnsNotFound()
    {
        // Arrange
        var item = new Item
        {
            Name = "Double Delete",
            Category = "Testing",
            Price = 1.00m
        };
        var createResponse = await _client.PostAsJsonAsync("/api/items", item);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        // Act — First delete
        var firstDelete = await _client.DeleteAsync($"/api/items/{created!.Id}");
        firstDelete.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Act — Second delete
        var secondDelete = await _client.DeleteAsync($"/api/items/{created.Id}");

        // Assert
        secondDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region Full CRUD Lifecycle

    [Fact]
    public async Task FullCrudLifecycle_CreateReadUpdateDelete()
    {
        // CREATE
        var item = new Item
        {
            Name = "Lifecycle Item",
            Description = "Full CRUD test",
            Category = "E2E",
            Price = 99.99m,
            Quantity = 50,
            IsActive = true
        };
        var createResponse = await _client.PostAsJsonAsync("/api/items", item);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createResponse.Content.ReadFromJsonAsync<Item>();

        // READ
        var getResponse = await _client.GetAsync($"/api/items/{created!.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var fetched = await getResponse.Content.ReadFromJsonAsync<Item>();
        fetched!.Name.Should().Be("Lifecycle Item");

        // UPDATE
        fetched.Name = "Updated Lifecycle Item";
        fetched.Price = 149.99m;
        var updateResponse = await _client.PutAsJsonAsync($"/api/items/{fetched.Id}", fetched);
        updateResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var updated = await updateResponse.Content.ReadFromJsonAsync<Item>();
        updated!.Name.Should().Be("Updated Lifecycle Item");
        updated.Price.Should().Be(149.99m);

        // SEARCH
        var searchResponse = await _client.GetAsync("/api/items/search?query=Lifecycle");
        searchResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var searchResults = await searchResponse.Content.ReadFromJsonAsync<List<Item>>();
        searchResults!.Should().Contain(i => i.Id == created.Id);

        // DELETE
        var deleteResponse = await _client.DeleteAsync($"/api/items/{created.Id}");
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // VERIFY DELETED
        var verifyResponse = await _client.GetAsync($"/api/items/{created.Id}");
        verifyResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion
}
