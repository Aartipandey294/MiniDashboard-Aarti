# MiniDashboard

A **WPF + ASP.NET Core Web API** mini dashboard application demonstrating clean architecture, MVVM pattern, CRUD operations, search, sorting, and comprehensive testing.

## 📋 Architecture Overview

```
MiniDashboard.sln
├── MiniDashboard.Shared          # Shared models, ViewModels, service interfaces (net8.0)
├── MiniDashboard.Api             # ASP.NET Core 8 Web API (backend)
├── MiniDashboard.App             # WPF MVVM desktop application (frontend)
├── MiniDashboard.Tests           # Unit tests (xUnit + Moq + FluentAssertions)
└── MiniDashboard.IntegrationTests # Integration tests (WebApplicationFactory)
```

### Layered Architecture (Backend)

```
Controller (HTTP layer) → Service (Business logic) → Repository (Data access)
     ↓                        ↓                           ↓
  ItemsController         ItemService              InMemoryItemRepository
```

- **Controllers** handle HTTP requests/responses and model validation
- **Services** contain business logic (sorting, validation rules)
- **Repository** abstracts data persistence (in-memory store with thread-safe access)
- All layers use **Dependency Injection** for loose coupling and testability

### MVVM Architecture (Frontend)

```
View (XAML) ←→ ViewModel (Commands + Properties) → Service (HTTP Client) → API
```

- **Views**: Pure XAML with data bindings — no code-behind logic
- **ViewModels**: Use `CommunityToolkit.Mvvm` for `ObservableObject`, `RelayCommand`, and source generators
- **Services**: `IItemApiService` abstracts API communication, enabling unit testing with mocks
- **DI Container**: `Microsoft.Extensions.DependencyInjection` registers all services at startup

## 🛠 Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- Visual Studio 2022 (17.8+) with **.NET desktop development** and **ASP.NET and web development** workloads
- Windows 10/11 (required for WPF)

## 🚀 Getting Started

### 1. Clone the Repository

```bash
git clone https://github.com/YourName/MiniDashboard-YourName.git
cd MiniDashboard-YourName
```

### 2. Build the Solution

```bash
dotnet build MiniDashboard.sln
```

### 3. Run the API

```bash
cd MiniDashboard.Api
dotnet run
```

The API will start at:
- **HTTPS**: `https://localhost:7201`
- **HTTP**: `http://localhost:5201`
- **Swagger UI**: Navigate to `https://localhost:7201` in your browser

### 4. Run the WPF Application

Open a **new terminal** (keep the API running):

```bash
cd MiniDashboard.App
dotnet run
```

Or launch from Visual Studio by setting **MiniDashboard.App** as the startup project.

> **Note**: The WPF app connects to the API at `https://localhost:7201`. Ensure the API is running first.

## 🧪 Running Tests

### All Tests
```bash
dotnet test MiniDashboard.sln
```

### Unit Tests Only
```bash
dotnet test MiniDashboard.Tests
```

### Integration Tests Only
```bash
dotnet test MiniDashboard.IntegrationTests
```

### With Verbosity and Coverage
```bash
dotnet test MiniDashboard.sln --verbosity normal --collect:"XPlat Code Coverage"
```

## 📚 API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/api/items` | Get all items (supports `?sortBy=name&descending=true`) |
| GET | `/api/items/{id}` | Get item by ID |
| GET | `/api/items/search?query=xyz` | Search items by name, description, or category |
| POST | `/api/items` | Create a new item |
| PUT | `/api/items/{id}` | Update an existing item |
| DELETE | `/api/items/{id}` | Delete an item |

### Query Parameters

- `sortBy`: Property to sort by — `name`, `category`, `price`, `quantity`, `createdat`
- `descending`: Set to `true` for descending sort order

### HTTP Status Codes

| Code | Meaning |
|------|---------|
| 200 | Success |
| 201 | Created (with Location header) |
| 204 | No Content (successful delete) |
| 400 | Bad Request (validation error) |
| 404 | Not Found |
| 500 | Internal Server Error |

## 🏗 Key Design Decisions

### SOLID Principles
- **Single Responsibility**: Each class has one purpose (controller handles HTTP, service handles logic, repository handles data)
- **Open/Closed**: New sort fields or search strategies can be added without modifying existing code
- **Liskov Substitution**: `IItemRepository` can be replaced with any implementation (e.g., EF Core, JSON file)
- **Interface Segregation**: Focused interfaces (`IItemService`, `IItemRepository`, `IItemApiService`)
- **Dependency Inversion**: All high-level modules depend on abstractions, not concrete implementations

### Thread Safety
The `InMemoryItemRepository` uses `SemaphoreSlim` for thread-safe concurrent access, and returns cloned objects to prevent external mutation of internal state.

### Error Handling
- Global exception middleware catches unhandled errors and returns consistent JSON responses
- WPF ViewModel wraps all async operations in try/catch with loading indicators
- Proper `CancellationToken` propagation throughout the async call chain

### Bonus: Local Caching
The `ItemApiService` implements a simple in-memory cache. When the API is unreachable, it serves cached data (with a 5-minute TTL) for read operations, enabling a basic offline mode.

## 🧰 Technology Stack

| Layer | Technology |
|-------|-----------|
| Backend | ASP.NET Core 8 Web API |
| Frontend | WPF (.NET 8) with MVVM |
| MVVM Toolkit | CommunityToolkit.Mvvm 8.2 |
| DI | Microsoft.Extensions.DependencyInjection |
| Logging | Serilog |
| API Docs | Swagger / OpenAPI (Swashbuckle) |
| Testing | xUnit, Moq, FluentAssertions |
| Integration Testing | Microsoft.AspNetCore.Mvc.Testing (WebApplicationFactory) |

## 📁 Project Structure Detail

```
MiniDashboard.Shared/
├── Models/
│   └── Item.cs                     # Shared DTO / domain model
├── Services/
│   └── IItemApiService.cs          # API client interface (testable)
└── ViewModels/
    ├── ViewModelBase.cs            # INotifyPropertyChanged base
    └── MainViewModel.cs            # Commands, properties, async ops

MiniDashboard.Api/
├── Controllers/
│   └── ItemsController.cs          # RESTful API endpoints
├── Services/
│   ├── IItemService.cs             # Business logic interface
│   └── ItemService.cs              # Business logic with sorting
├── Repositories/
│   ├── IItemRepository.cs          # Data access interface
│   └── InMemoryItemRepository.cs   # Thread-safe in-memory store
├── Middleware/
│   └── GlobalExceptionMiddleware.cs # Centralized error handling
└── Program.cs                       # DI registration & pipeline

MiniDashboard.App/
├── Views/
│   ├── MainWindow.xaml             # MVVM-bound UI (no code-behind logic)
│   └── MainWindow.xaml.cs          # DataContext assignment only
├── Services/
│   └── ItemApiService.cs           # HttpClient implementation + caching
├── Converters/
│   └── Converters.cs               # BoolToVisibility, NullToVisibility
└── App.xaml.cs                      # DI container configuration

MiniDashboard.Tests/
├── Controllers/
│   └── ItemsControllerTests.cs     # 15 controller unit tests
├── Services/
│   └── ItemServiceTests.cs         # 13 service unit tests
└── ViewModels/
    └── MainViewModelTests.cs       # 15 ViewModel unit tests

MiniDashboard.IntegrationTests/
├── MiniDashboardApiFactory.cs      # WebApplicationFactory setup
└── ItemsApiIntegrationTests.cs     # 16 end-to-end HTTP tests
```
