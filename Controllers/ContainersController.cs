using Microsoft.AspNetCore.Mvc;
using AzureBlobStorage.Api.Models.Requests;
using AzureBlobStorage.Api.Services;

namespace AzureBlobStorage.Api.Controllers;

[ApiController]
[Route("api/containers")]
[Produces("application/json")]
public class ContainersController : ControllerBase
{
    private readonly IBlobStorageService _storage;

    public ContainersController(IBlobStorageService storage) => _storage = storage;

    /// <summary>List all containers in the storage account.</summary>
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var containers = await _storage.ListContainersAsync(ct);
        return Ok(containers);
    }

    /// <summary>Create a new container.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateContainerRequest request, CancellationToken ct)
    {
        var container = await _storage.CreateContainerAsync(request, ct);
        return CreatedAtAction(nameof(List), container);
    }

    /// <summary>Delete a container and all its blobs.</summary>
    [HttpDelete("{containerName}")]
    public async Task<IActionResult> Delete(string containerName, CancellationToken ct)
    {
        await _storage.DeleteContainerAsync(containerName, ct);
        return NoContent();
    }
}
