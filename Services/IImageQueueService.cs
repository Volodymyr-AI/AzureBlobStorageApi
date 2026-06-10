namespace AzureBlobStorage.Api.Services;

public interface IImageQueueService
{
    Task EnqueueImageAsync(string fileName, CancellationToken ct = default);
}
