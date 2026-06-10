using Azure.Storage.Queues;

namespace AzureBlobStorage.Api.Services;

public class ImageQueueService : IImageQueueService
{
    private const string QueueName = "new-images";
    private readonly QueueServiceClient _queueServiceClient;

    public ImageQueueService(QueueServiceClient queueServiceClient)
    {
        _queueServiceClient = queueServiceClient;
    }

    public async Task EnqueueImageAsync(string fileName, CancellationToken ct = default)
    {
        var queue = _queueServiceClient.GetQueueClient(QueueName);
        await queue.CreateIfNotExistsAsync(cancellationToken: ct);
        await queue.SendMessageAsync(fileName, ct);
    }
}
