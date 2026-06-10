using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using AzureBlobStorage.WebJob;
using AzureBlobStorage.WebJob.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureAppConfiguration((context, config) =>
    {
        config.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false);
        config.AddJsonFile(
            $"appsettings.{context.HostingEnvironment.EnvironmentName}.json",
            optional: true,
            reloadOnChange: false);
        config.AddEnvironmentVariables();
    })
    .ConfigureServices((context, services) =>
    {
        var connectionString = context.Configuration["AzureBlobStorage:ConnectionString"]
            ?? throw new InvalidOperationException(
                "AzureBlobStorage:ConnectionString is missing from configuration.");

        services.AddSingleton(new BlobServiceClient(connectionString));
        services.AddSingleton(new QueueClient(connectionString, "new-images"));
        services.AddSingleton<ImageProcessor>();
        services.AddHostedService<QueueWorker>();
    })
    .Build();

await host.RunAsync();
