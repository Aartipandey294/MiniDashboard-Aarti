using Microsoft.AspNetCore.Mvc;
using MiniDashboard.Api.Services;
using MiniDashboard.Shared.Models;

namespace MiniDashboard.Api.Controllers;


[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class ItemsController : ControllerBase
{
    private readonly IItemService _service;
    private readonly ILogger<ItemsController> _logger;

    public ItemsController(IItemService service, ILogger<ItemsController> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Retrieves all items with optional sorting.
    /// </summary>
    /// <param name="sortBy">Property to sort by (name, category, price, quantity, createdat).</param>
    /// <param name="descending">Sort in descending order when true.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>A list of all items.</returns>
    /// <response code="200">Returns the list of items.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<Item>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<Item>>> GetAll(
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = false,
        CancellationToken cancellationToken = default)
    {
        var items = await _service.GetAllItemsAsync(sortBy, descending, cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Retrieves a specific item by its ID.
    /// </summary>
    /// <param name="id">The item ID.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The requested item.</returns>
    /// <response code="200">Returns the item.</response>
    /// <response code="404">Item not found.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(Item), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Item>> GetById(int id, CancellationToken cancellationToken = default)
    {
        var item = await _service.GetItemByIdAsync(id, cancellationToken);
        if (item is null)
        {
            return NotFound(new { message = $"Item with ID {id} was not found." });
        }

        return Ok(item);
    }

    /// <summary>
    /// Searches items by name, description, or category.
    /// </summary>
    /// <param name="query">Search term.</param>
    /// <param name="sortBy">Property to sort by.</param>
    /// <param name="descending">Sort in descending order when true.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>Matching items.</returns>
    /// <response code="200">Returns matching items.</response>
    /// <response code="400">Query parameter is missing.</response>
    [HttpGet("search")]
    [ProducesResponseType(typeof(IEnumerable<Item>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IEnumerable<Item>>> Search(
        [FromQuery] string? query,
        [FromQuery] string? sortBy = null,
        [FromQuery] bool descending = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return BadRequest(new { message = "Search query parameter 'query' is required." });
        }

        var items = await _service.SearchItemsAsync(query, sortBy, descending, cancellationToken);
        return Ok(items);
    }

    /// <summary>
    /// Creates a new item.
    /// </summary>
    /// <param name="item">The item to create.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The newly created item.</returns>
    /// <response code="201">Item created successfully.</response>
    /// <response code="400">Invalid item data.</response>
    [HttpPost]
    [ProducesResponseType(typeof(Item), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<Item>> Create(
        [FromBody] Item item,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var created = await _service.CreateItemAsync(item, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Updates an existing item.
    /// </summary>
    /// <param name="id">The ID of the item to update.</param>
    /// <param name="item">The updated item data.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The updated item.</returns>
    /// <response code="200">Item updated successfully.</response>
    /// <response code="400">Invalid item data.</response>
    /// <response code="404">Item not found.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(Item), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Item>> Update(
        int id,
        [FromBody] Item item,
        CancellationToken cancellationToken = default)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var updated = await _service.UpdateItemAsync(id, item, cancellationToken);
        if (updated is null)
        {
            return NotFound(new { message = $"Item with ID {id} was not found." });
        }

        return Ok(updated);
    }

    /// <summary>
    /// Deletes an item by its ID.
    /// </summary>
    /// <param name="id">The ID of the item to delete.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>No content on success.</returns>
    /// <response code="204">Item deleted successfully.</response>
    /// <response code="404">Item not found.</response>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken = default)
    {
        var result = await _service.DeleteItemAsync(id, cancellationToken);
        if (!result)
        {
            return NotFound(new { message = $"Item with ID {id} was not found." });
        }

        return NoContent();
    }
}
