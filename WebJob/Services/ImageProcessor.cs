using Azure.Storage.Blobs;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace AzureBlobStorage.WebJob.Services;

public class ImageProcessor
{
    private const string BigImagesContainer = "big-images";
    private const string SmallImagesContainer = "small-images";
    private const int MaxWidth = 800;
    private const int MaxHeight = 600;
    private const int JpegQuality = 75;

    private readonly BlobServiceClient _blobServiceClient;
    private readonly ILogger<ImageProcessor> _logger;

    public ImageProcessor(BlobServiceClient blobServiceClient, ILogger<ImageProcessor> logger)
    {
        _blobServiceClient = blobServiceClient;
        _logger = logger;
    }

    public async Task ProcessAsync(string fileName, CancellationToken ct)
    {
        _logger.LogInformation("Downloading '{FileName}' from '{Container}'", fileName, BigImagesContainer);

        var bigContainer = _blobServiceClient.GetBlobContainerClient(BigImagesContainer);
        var sourceBlob = bigContainer.GetBlobClient(fileName);

        using var downloadBuffer = new MemoryStream();
        await sourceBlob.DownloadToAsync(downloadBuffer, ct);
        downloadBuffer.Position = 0;

        _logger.LogInformation("Compressing '{FileName}'", fileName);

        using var original = SKBitmap.Decode(downloadBuffer);
        if (original is null)
            throw new InvalidOperationException($"Cannot decode image '{fileName}' — unsupported format.");

        var (newWidth, newHeight) = ScaleDown(original.Width, original.Height);

        using var resized = original.Resize(new SKImageInfo(newWidth, newHeight), SKFilterQuality.Medium);
        using var skImage = SKImage.FromBitmap(resized);
        using var encoded = skImage.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);

        _logger.LogInformation(
            "Uploading compressed '{FileName}' ({W}x{H}, q{Q}) to '{Container}'",
            fileName, newWidth, newHeight, JpegQuality, SmallImagesContainer);

        var smallContainer = _blobServiceClient.GetBlobContainerClient(SmallImagesContainer);
        await smallContainer.CreateIfNotExistsAsync(cancellationToken: ct);

        var destBlob = smallContainer.GetBlobClient(fileName);
        await using var uploadStream = encoded.AsStream();
        await destBlob.UploadAsync(uploadStream, overwrite: true, cancellationToken: ct);

        _logger.LogInformation("Done — '{FileName}' saved to '{Container}'", fileName, SmallImagesContainer);
    }

    private static (int Width, int Height) ScaleDown(int width, int height)
    {
        if (width <= MaxWidth && height <= MaxHeight)
            return (width, height);

        double scale = Math.Min((double)MaxWidth / width, (double)MaxHeight / height);
        return ((int)(width * scale), (int)(height * scale));
    }
}
