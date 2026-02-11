using MiniDashboard.Api.Middleware;
using MiniDashboard.Api.Repositories;
using MiniDashboard.Api.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog for structured logging
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Register services using Dependency Injection (Controllers → Services → Repository)
builder.Services.AddSingleton<IItemRepository, InMemoryItemRepository>();
builder.Services.AddScoped<IItemService, ItemService>();

builder.Services.AddControllers();

// Configure Swagger/OpenAPI documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MiniDashboard API",
        Version = "v1",
        Description = "A RESTful API for managing items in the Mini Dashboard system. " +
                      "Supports CRUD operations, search, and sorting.",
        Contact = new Microsoft.OpenApi.Models.OpenApiContact
        {
            Name = "Daifuku Technical Assessment"
        }
    });

    // Include XML comments for Swagger documentation
    var xmlFile = $"{System.Reflection.Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        options.IncludeXmlComments(xmlPath);
    }
});

// Configure CORS to allow WPF client to communicate with the API
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowWpfClient", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MiniDashboard API v1");
        options.RoutePrefix = string.Empty; // Swagger UI at root
    });
}

app.UseCors("AllowWpfClient");
app.MapControllers();

Log.Information("MiniDashboard API starting on {Urls}", string.Join(", ", app.Urls));

app.Run();

// Make Program class accessible for integration testing with WebApplicationFactory
public partial class Program { }
