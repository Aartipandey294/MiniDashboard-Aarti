using FluentAssertions;
using Microsoft.Extensions.Logging;
using MiniDashboard.Shared.Services;
using MiniDashboard.Shared.ViewModels;
using MiniDashboard.Shared.Models;
using Moq;
using Xunit;

namespace MiniDashboard.Tests.ViewModels;

/// <summary>
/// Unit tests for <see cref="MainViewModel"/>.
/// Tests MVVM commands, property changes, loading states, and error handling.
/// Uses Moq to mock <see cref="IItemApiService"/>.
/// </summary>
public class MainViewModelTests
{
    private readonly Mock<IItemApiService> _mockApiService;
    private readonly Mock<ILogger<MainViewModel>> _mockLogger;
    private readonly MainViewModel _viewModel;

    public MainViewModelTests()
    {
        _mockApiService = new Mock<IItemApiService>();
        _mockLogger = new Mock<ILogger<MainViewModel>>();
        _viewModel = new MainViewModel(_mockApiService.Object, _mockLogger.Object);
    }

    #region LoadItems

    [Fact]
    public async Task LoadItemsCommand_PopulatesItemsCollection()
    {
        // Arrange
        var items = new List<Item>
        {
            new() { Id = 1, Name = "Item 1" },
            new() { Id = 2, Name = "Item 2" }
        };
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        // Act
        await _viewModel.LoadItemsCommand.ExecuteAsync(null);

        // Assert
        _viewModel.Items.Should().HaveCount(2);
        _viewModel.ErrorMessage.Should().BeNull();
    }

    [Fact]
    public async Task LoadItemsCommand_SetsAndClearsIsLoading()
    {
        // Arrange
        var loadingStates = new List<bool>();
        _viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsLoading))
                loadingStates.Add(_viewModel.IsLoading);
        };

        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _viewModel.LoadItemsCommand.ExecuteAsync(null);

        // Assert
        loadingStates.Should().Contain(true);  // Was set to true during loading
        _viewModel.IsLoading.Should().BeFalse(); // Reset after completion
    }

    [Fact]
    public async Task LoadItemsCommand_OnApiError_SetsErrorMessage()
    {
        // Arrange
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("Connection refused"));

        // Act
        await _viewModel.LoadItemsCommand.ExecuteAsync(null);

        // Assert
        _viewModel.ErrorMessage.Should().NotBeNullOrEmpty();
        _viewModel.ErrorMessage.Should().Contain("Unable to connect");
    }

    [Fact]
    public async Task LoadItemsCommand_SetsStatusMessage()
    {
        // Arrange
        var items = new List<Item> { new() { Id = 1, Name = "Only Item" } };
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        // Act
        await _viewModel.LoadItemsCommand.ExecuteAsync(null);

        // Assert
        _viewModel.StatusMessage.Should().Contain("1 items");
    }

    #endregion

    #region Search

    [Fact]
    public async Task SearchCommand_WithQuery_CallsSearchApi()
    {
        // Arrange
        _viewModel.SearchQuery = "keyboard";
        var items = new List<Item> { new() { Id = 1, Name = "Keyboard" } };
        _mockApiService.Setup(s => s.SearchAsync("keyboard", It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(items);

        // Act
        await _viewModel.SearchCommand.ExecuteAsync(null);

        // Assert
        _viewModel.Items.Should().ContainSingle();
        _mockApiService.Verify(
            s => s.SearchAsync("keyboard", It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SearchCommand_EmptyQuery_LoadsAllItems()
    {
        // Arrange
        _viewModel.SearchQuery = "";
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _viewModel.SearchCommand.ExecuteAsync(null);

        // Assert
        _mockApiService.Verify(
            s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    #endregion

    #region AddNew

    [Fact]
    public void AddNewCommand_SetsEditingStateCorrectly()
    {
        // Act
        _viewModel.AddNewCommand.Execute(null);

        // Assert
        _viewModel.IsEditing.Should().BeTrue();
        _viewModel.IsNewItem.Should().BeTrue();
        _viewModel.EditName.Should().BeEmpty();
        _viewModel.EditDescription.Should().BeEmpty();
        _viewModel.EditCategory.Should().BeEmpty();
        _viewModel.EditPrice.Should().BeEmpty();
        _viewModel.EditQuantity.Should().Be(0);
        _viewModel.EditIsActive.Should().BeTrue();
    }

    #endregion

    #region EditSelected

    [Fact]
    public void EditSelectedCommand_WithSelectedItem_PopulatesEditFields()
    {
        // Arrange
        _viewModel.SelectedItem = new Item
        {
            Id = 1,
            Name = "Test",
            Description = "Desc",
            Category = "Cat",
            Price = 19.99m,
            Quantity = 5,
            IsActive = false
        };

        // Act
        _viewModel.EditSelectedCommand.Execute(null);

        // Assert
        _viewModel.IsEditing.Should().BeTrue();
        _viewModel.IsNewItem.Should().BeFalse();
        _viewModel.EditName.Should().Be("Test");
        _viewModel.EditDescription.Should().Be("Desc");
        _viewModel.EditCategory.Should().Be("Cat");
        _viewModel.EditPrice.Should().Be("19.99");
        _viewModel.EditQuantity.Should().Be(5);
        _viewModel.EditIsActive.Should().BeFalse();
    }

    [Fact]
    public void EditSelectedCommand_WithNoSelection_DoesNothing()
    {
        // Arrange
        _viewModel.SelectedItem = null;

        // Act
        _viewModel.EditSelectedCommand.Execute(null);

        // Assert
        _viewModel.IsEditing.Should().BeFalse();
    }

    #endregion

    #region Save

    [Fact]
    public async Task SaveCommand_NewItem_CallsCreateApi()
    {
        // Arrange
        _viewModel.AddNewCommand.Execute(null);
        _viewModel.EditName = "New Product";
        _viewModel.EditCategory = "Electronics";
        _viewModel.EditPrice = "29.99";

        _mockApiService.Setup(s => s.CreateAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Item { Id = 1, Name = "New Product" });
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _mockApiService.Verify(s => s.CreateAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()), Times.Once);
        _viewModel.IsEditing.Should().BeFalse();
    }

    [Fact]
    public async Task SaveCommand_EmptyName_SetsErrorAndDoesNotSave()
    {
        // Arrange
        _viewModel.AddNewCommand.Execute(null);
        _viewModel.EditName = "";
        _viewModel.EditCategory = "Test";
        _viewModel.EditPrice = "10";

        // Act
        await _viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _viewModel.ErrorMessage.Should().Contain("Name is required");
        _mockApiService.Verify(s => s.CreateAsync(It.IsAny<Item>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SaveCommand_EmptyCategory_SetsErrorMessage()
    {
        // Arrange
        _viewModel.AddNewCommand.Execute(null);
        _viewModel.EditName = "Product";
        _viewModel.EditCategory = "";
        _viewModel.EditPrice = "10";

        // Act
        await _viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _viewModel.ErrorMessage.Should().Contain("Category is required");
    }

    [Fact]
    public async Task SaveCommand_ZeroPrice_SetsErrorMessage()
    {
        // Arrange
        _viewModel.AddNewCommand.Execute(null);
        _viewModel.EditName = "Product";
        _viewModel.EditCategory = "Cat";
        _viewModel.EditPrice = "";

        // Act
        await _viewModel.SaveCommand.ExecuteAsync(null);

        // Assert
        _viewModel.ErrorMessage.Should().Contain("Price must be a valid number greater than zero");
    }

    #endregion

    #region Delete

    [Fact]
    public async Task DeleteSelectedCommand_WithSelectedItem_CallsDeleteApi()
    {
        // Arrange
        _viewModel.SelectedItem = new Item { Id = 5, Name = "ToDelete" };
        _mockApiService.Setup(s => s.DeleteAsync(5, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        _mockApiService.Setup(s => s.GetAllAsync(It.IsAny<string>(), It.IsAny<bool>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Item>());

        // Act
        await _viewModel.DeleteSelectedCommand.ExecuteAsync(null);

        // Assert
        _mockApiService.Verify(s => s.DeleteAsync(5, It.IsAny<CancellationToken>()), Times.Once);
        _viewModel.SelectedItem.Should().BeNull();
    }

    #endregion

    #region CancelEdit

    [Fact]
    public void CancelEditCommand_ResetsEditingState()
    {
        // Arrange
        _viewModel.AddNewCommand.Execute(null);
        _viewModel.IsEditing.Should().BeTrue();

        // Act
        _viewModel.CancelEditCommand.Execute(null);

        // Assert
        _viewModel.IsEditing.Should().BeFalse();
        _viewModel.ErrorMessage.Should().BeNull();
    }

    #endregion

    #region Constructor validation

    [Fact]
    public void Constructor_NullApiService_ThrowsArgumentNullException()
    {
        var act = () => new MainViewModel(null!, _mockLogger.Object);
        act.Should().Throw<ArgumentNullException>().WithParameterName("apiService");
    }

    [Fact]
    public void Constructor_InitializesCollections()
    {
        _viewModel.Items.Should().NotBeNull();
        _viewModel.Items.Should().BeEmpty();
        _viewModel.SortOptions.Should().NotBeEmpty();
    }

    #endregion
}
