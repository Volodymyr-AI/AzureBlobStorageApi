using Azure.Storage.Queues;
using AzureBlobStorage.WebJob.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AzureBlobStorage.WebJob;

public class QueueWorker : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan MessageVisibilityTimeout = TimeSpan.FromMinutes(5);

    private readonly QueueClient _queueClient;
    private readonly ImageProcessor _processor;
    private readonly ILogger<QueueWorker> _logger;

    public QueueWorker(QueueClient queueClient, ImageProcessor processor, ILogger<QueueWorker> logger)
    {
        _queueClient = queueClient;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await _queueClient.CreateIfNotExistsAsync(cancellationToken: stoppingToken);
        _logger.LogInformation("QueueWorker started — polling '{Queue}'", _queueClient.Name);

        while (!stoppingToken.IsCancellationRequested)
        {
            var messages = await _queueClient.ReceiveMessagesAsync(
                maxMessages: 1,
                visibilityTimeout: MessageVisibilityTimeout,
                cancellationToken: stoppingToken);

            if (messages.Value.Length == 0)
            {
                await Task.Delay(PollingInterval, stoppingToken);
                continue;
            }

            var message = messages.Value[0];
            var fileName = message.MessageText;

            _logger.LogInformation("Received message: '{FileName}'", fileName);

            try
            {
                await _processor.ProcessAsync(fileName, stoppingToken);
                await _queueClient.DeleteMessageAsync(message.MessageId, message.PopReceipt, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to process '{FileName}' — message will retry after visibility timeout", fileName);
            }
        }
    }
}
