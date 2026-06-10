using Microsoft.AspNetCore.Mvc;
using AzureBlobStorage.Api.Models.Requests;
using AzureBlobStorage.Api.Services;

namespace AzureBlobStorage.Api.Controllers;

[ApiController]
[Route("api/containers/{containerName}/blobs")]
[Produces("application/json")]
public class BlobsController : ControllerBase
{
    private readonly IBlobStorageService _storage;

    public BlobsController(IBlobStorageService storage) => _storage = storage;

    /// <summary>
    /// List blobs in a container with optional prefix filter and cursor-based pagination.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> List(
        string containerName,
        [FromQuery] string? prefix = null,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? continuationToken = null,
        CancellationToken ct = default)
    {
        var result = await _storage.ListBlobsAsync(containerName, prefix, pageSize, continuationToken, ct);
        return Ok(result);
    }

    /// <summary>
    /// Upload a blob. Supports any file type via multipart/form-data.
    /// Optional metadata can be passed as JSON-encoded header: X-Blob-Metadata: {"key":"value"}
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(512 * 1024 * 1024)] // 512 MB
    public async Task<IActionResult> Upload(
        string containerName,
        IFormFile file,
        [FromQuery] bool overwrite = true,
        [FromHeader(Name = "X-Blob-Metadata")] string? metadataJson = null,
        CancellationToken ct = default)
    {
        IDictionary<string, string>? metadata = null;
        if (!string.IsNullOrWhiteSpace(metadataJson))
        {
            metadata = System.Text.Json.JsonSerializer
                .Deserialize<Dictionary<string, string>>(metadataJson);
        }

        await using var stream = file.OpenReadStream();
        var result = await _storage.UploadBlobAsync(
            containerName,
            file.FileName,
            stream,
            file.ContentType ?? "application/octet-stream",
            metadata,
            overwrite,
            ct);

        return CreatedAtAction(nameof(GetProperties), new { containerName, blobName = file.FileName }, result);
    }

    /// <summary>Get blob properties and metadata.</summary>
    [HttpGet("{blobName}")]
    public async Task<IActionResult> GetProperties(
        string containerName,
        string blobName,
        CancellationToken ct)
    {
        var props = await _storage.GetBlobPropertiesAsync(containerName, blobName, ct);
        return Ok(props);
    }

    /// <summary>Download a blob as a file.</summary>
    [HttpGet("{blobName}/download")]
    public async Task<IActionResult> Download(
        string containerName,
        string blobName,
        CancellationToken ct)
    {
        var (content, contentType, fileName) = await _storage.DownloadBlobAsync(containerName, blobName, ct);
        return File(content, contentType, fileName);
    }

    /// <summary>Delete a blob (including all its snapshots).</summary>
    [HttpDelete("{blobName}")]
    public async Task<IActionResult> Delete(
        string containerName,
        string blobName,
        CancellationToken ct)
    {
        await _storage.DeleteBlobAsync(containerName, blobName, ct);
        return NoContent();
    }

    /// <summary>Replace all metadata on a blob.</summary>
    [HttpPut("{blobName}/metadata")]
    public async Task<IActionResult> SetMetadata(
        string containerName,
        string blobName,
        [FromBody] IDictionary<string, string> metadata,
        CancellationToken ct)
    {
        var result = await _storage.SetBlobMetadataAsync(containerName, blobName, metadata, ct);
        return Ok(result);
    }

    /// <summary>Generate a time-limited SAS token URI for a blob.</summary>
    [HttpPost("{blobName}/sas")]
    public async Task<IActionResult> GenerateSas(
        string containerName,
        string blobName,
        [FromBody] GenerateSasTokenRequest request,
        CancellationToken ct)
    {
        // Ensure blobName in route matches the request body
        var resolvedRequest = request with { BlobName = blobName };
        var result = await _storage.GenerateSasTokenAsync(containerName, resolvedRequest, ct);
        return Ok(result);
    }
}
