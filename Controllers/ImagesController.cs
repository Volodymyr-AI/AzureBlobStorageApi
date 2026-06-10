using Microsoft.AspNetCore.Mvc;
using AzureBlobStorage.Api.Services;

namespace AzureBlobStorage.Api.Controllers;

[ApiController]
[Route("api/images")]
[Produces("application/json")]
public class ImagesController : ControllerBase
{
    private const string BigImagesContainer = "big-images";

    private readonly IBlobStorageService _storage;
    private readonly IImageQueueService _queue;

    public ImagesController(IBlobStorageService storage, IImageQueueService queue)
    {
        _storage = storage;
        _queue = queue;
    }

    /// <summary>
    /// Upload an image to the big-images container and enqueue it for compression.
    /// The WebJob will pick it up, compress it, and store the result in small-images.
    /// </summary>
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(512 * 1024 * 1024)]
    public async Task<IActionResult> UploadImage(
        IFormFile file,
        CancellationToken ct = default)
    {
        await using var stream = file.OpenReadStream();
        var result = await _storage.UploadBlobAsync(
            BigImagesContainer,
            file.FileName,
            stream,
            file.ContentType ?? "image/jpeg",
            metadata: null,
            overwrite: true,
            ct);

        await _queue.EnqueueImageAsync(file.FileName, ct);

        return Ok(result);
    }
}
