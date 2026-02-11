using System.Collections.ObjectModel;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using MiniDashboard.Shared.Services;
using MiniDashboard.Shared.Models;

namespace MiniDashboard.Shared.ViewModels;

/// <summary>
/// Main ViewModel for the Mini Dashboard.
/// Implements MVVM pattern with:
/// - ObservableCollection for data binding
/// - INotifyPropertyChanged via ObservableObject
/// - RelayCommand / AsyncRelayCommand for Commands
/// - Async/await for all API calls
/// - Loading indicators and error handling
/// </summary>
public partial class MainViewModel : ViewModelBase
{
    private readonly IItemApiService _apiService;
    private readonly ILogger<MainViewModel> _logger;

    public MainViewModel(IItemApiService apiService, ILogger<MainViewModel> logger)
    {
        _apiService = apiService ?? throw new ArgumentNullException(nameof(apiService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        Items = new ObservableCollection<Item>();
        SortOptions = new ObservableCollection<string>
        {
            "Name", "Category", "Price", "Quantity", "CreatedAt"
        };
        _selectedSortOption = "Name";
    }

    // ──────────────────────────────────────────────
    // Observable Properties
    // ──────────────────────────────────────────────

    public ObservableCollection<Item> Items { get; }
    public ObservableCollection<string> SortOptions { get; }

    [ObservableProperty]
    private Item? _selectedItem;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private string _selectedSortOption;

    [ObservableProperty]
    private bool _isSortDescending;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private bool _isEditing;

    // Edit form fields
    [ObservableProperty]
    private string _editName = string.Empty;

    [ObservableProperty]
    private string _editDescription = string.Empty;

    [ObservableProperty]
    private string _editCategory = string.Empty;

    [ObservableProperty]
    private string _editPrice = string.Empty;

    [ObservableProperty]
    private int _editQuantity;

    [ObservableProperty]
    private bool _editIsActive = true;

    [ObservableProperty]
    private bool _isNewItem;

    // ──────────────────────────────────────────────
    // Commands
    // ──────────────────────────────────────────────

    /// <summary>
    /// Loads all items from the API.
    /// </summary>
    [RelayCommand]
    private async Task LoadItemsAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var items = await _apiService.GetAllAsync(
                SelectedSortOption, IsSortDescending);

            Items.Clear();
            foreach (var item in items)
            {
                Items.Add(item);
            }

            StatusMessage = $"Loaded {Items.Count} items.";
        });
    }

    /// <summary>
    /// Searches items based on the current search query.
    /// </summary>
    [RelayCommand]
    private async Task SearchAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            await LoadItemsAsync();
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var items = await _apiService.SearchAsync(
                SearchQuery, SelectedSortOption, IsSortDescending);

            Items.Clear();
            foreach (var item in items)
            {
                Items.Add(item);
            }

            StatusMessage = $"Found {Items.Count} items matching '{SearchQuery}'.";
        });
    }

    /// <summary>
    /// Re-sorts the current results.
    /// </summary>
    [RelayCommand]
    private async Task SortAsync()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            await LoadItemsAsync();
        }
        else
        {
            await SearchAsync();
        }
    }

    /// <summary>
    /// Prepares the form for adding a new item.
    /// </summary>
    [RelayCommand]
    private void AddNew()
    {
        IsNewItem = true;
        IsEditing = true;
        SelectedItem = null;

        EditName = string.Empty;
        EditDescription = string.Empty;
        EditCategory = string.Empty;
        EditPrice = string.Empty;
        EditQuantity = 0;
        EditIsActive = true;
        ErrorMessage = null;
    }

    /// <summary>
    /// Prepares the form for editing the selected item.
    /// </summary>
    [RelayCommand]
    private void EditSelected()
    {
        if (SelectedItem is null) return;

        IsNewItem = false;
        IsEditing = true;

        EditName = SelectedItem.Name;
        EditDescription = SelectedItem.Description;
        EditCategory = SelectedItem.Category;
        EditPrice = SelectedItem.Price.ToString("F2");
        EditQuantity = SelectedItem.Quantity;
        EditIsActive = SelectedItem.IsActive;
        ErrorMessage = null;
    }

    /// <summary>
    /// Saves the current edit form (creates or updates).
    /// </summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(EditName))
        {
            ErrorMessage = "Name is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(EditCategory))
        {
            ErrorMessage = "Category is required.";
            return;
        }

        if (!decimal.TryParse(EditPrice, out var price) || price <= 0)
        {
            ErrorMessage = "Price must be a valid number greater than zero.";
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var item = new Item
            {
                Name = EditName,
                Description = EditDescription,
                Category = EditCategory,
                Price = price,
                Quantity = EditQuantity,
                IsActive = EditIsActive
            };

            if (IsNewItem)
            {
                var created = await _apiService.CreateAsync(item);
                StatusMessage = $"Item '{created.Name}' created successfully.";
            }
            else if (SelectedItem is not null)
            {
                var updated = await _apiService.UpdateAsync(SelectedItem.Id, item);
                if (updated is null)
                {
                    ErrorMessage = "Item not found. It may have been deleted.";
                    return;
                }
                StatusMessage = $"Item '{updated.Name}' updated successfully.";
            }

            IsEditing = false;
            await LoadItemsAsync();
        });
    }

    /// <summary>
    /// Cancels the current edit operation.
    /// </summary>
    [RelayCommand]
    private void CancelEdit()
    {
        IsEditing = false;
        ErrorMessage = null;
    }

    /// <summary>
    /// Deletes the selected item with confirmation.
    /// </summary>
    [RelayCommand]
    private async Task DeleteSelectedAsync()
    {
        if (SelectedItem is null) return;

        var itemName = SelectedItem.Name;
        var itemId = SelectedItem.Id;

        await ExecuteWithLoadingAsync(async () =>
        {
            var result = await _apiService.DeleteAsync(itemId);
            if (!result)
            {
                ErrorMessage = $"Item '{itemName}' not found. It may have already been deleted.";
                return;
            }

            StatusMessage = $"Item '{itemName}' deleted successfully.";
            SelectedItem = null;
            await LoadItemsAsync();
        });
    }

    /// <summary>
    /// Clears the search query and reloads all items.
    /// </summary>
    [RelayCommand]
    private async Task ClearSearchAsync()
    {
        SearchQuery = string.Empty;
        await LoadItemsAsync();
    }

    // ──────────────────────────────────────────────
    // Helper Methods
    // ──────────────────────────────────────────────

    /// <summary>
    /// Wraps an async operation with loading indicator and error handling.
    /// </summary>
    private async Task ExecuteWithLoadingAsync(Func<Task> operation)
    {
        try
        {
            IsLoading = true;
            ErrorMessage = null;
            await operation();
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP request failed");
            ErrorMessage = "Unable to connect to the API. Please ensure the server is running.";
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Request timed out");
            ErrorMessage = "The request timed out. Please try again.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error occurred");
            ErrorMessage = $"An unexpected error occurred: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
