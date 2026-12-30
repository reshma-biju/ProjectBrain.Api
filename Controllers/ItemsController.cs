using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProjectBrain.Api.DTOs.Items;
using ProjectBrain.Api.Services;
using ProjectBrain.Api.Validation;

namespace ProjectBrain.Api.Controllers;

[ApiController]
[Route("api/projects/{projectId:guid}/items")]
[Authorize]
public class ItemsController : ControllerBase
{
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    // GET: api/projects/{projectId}/items
    // Supports optional search, status and type filtering.
    [HttpGet]
    [ProducesResponseType(typeof(List<ItemResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<ItemResponse>>> GetAll(
        Guid projectId,
        [FromQuery] string? search,
        [FromQuery,AllowedItemStatus(AllowEmpty = true)] string? status,
        [FromQuery,AllowedItemType(AllowEmpty = true)] string? type,
        CancellationToken cancellationToken)
    {
        var items = await _itemService.GetAllAsync(
            projectId,
            search,
            status,
            type,
            cancellationToken
        );

        if (items == null)
        {
            return NotFound();
        }

        return Ok(items);
    }

    // GET: api/projects/{projectId}/items/{itemId}
    [HttpGet("{itemId:guid}")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> GetById(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var item = await _itemService.GetByIdAsync(
            projectId,
            itemId,
            cancellationToken
        );

        if (item == null)
        {
            return NotFound();
        }

        return Ok(item);
    }

    // POST: api/projects/{projectId}/items
    [HttpPost]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> Create(
        Guid projectId,
        CreateItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _itemService.CreateAsync(
            projectId,
            request,
            cancellationToken
        );

        if (item == null)
        {
            return NotFound();
        }

        return CreatedAtAction(
            nameof(GetById),
            new { projectId = projectId, itemId = item.Id },
            item
        );
    }

    // PUT: api/projects/{projectId}/items/{itemId}
    [HttpPut("{itemId:guid}")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> Update(
        Guid projectId,
        Guid itemId,
        UpdateItemRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _itemService.UpdateAsync(
            projectId,
            itemId,
            request,
            cancellationToken
        );

        if (item == null)
        {
            return NotFound();
        }

        return Ok(item);
    }

    // PATCH: api/projects/{projectId}/items/{itemId}/status
    [HttpPatch("{itemId:guid}/status")]
    [ProducesResponseType(typeof(ItemResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemResponse>> ChangeStatus(
        Guid projectId,
        Guid itemId,
        ChangeItemStatusRequest request,
        CancellationToken cancellationToken)
    {
        var item = await _itemService.ChangeStatusAsync(
            projectId,
            itemId,
            request,
            cancellationToken
        );

        if (item == null)
        {
            return NotFound();
        }

        return Ok(item);
    }

    // DELETE: api/projects/{projectId}/items/{itemId}
    [HttpDelete("{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(
        Guid projectId,
        Guid itemId,
        CancellationToken cancellationToken)
    {
        var deleted = await _itemService.DeleteAsync(
            projectId,
            itemId,
            cancellationToken
        );

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
