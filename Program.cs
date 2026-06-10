using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using AzureBlobStorage.Api;
using AzureBlobStorage.Api.Services;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// ── Azure Blob Storage ─────────────────────────────────────────────────────────
var connectionString = builder.Configuration["AzureBlobStorage:ConnectionString"]
    ?? throw new InvalidOperationException(
        "Azure Blob Storage connection string is missing. " +
        "Set AzureBlobStorage:ConnectionString in appsettings or environment variables.");

builder.Services.AddSingleton(_ => new BlobServiceClient(connectionString));
builder.Services.AddSingleton(_ => new QueueServiceClient(connectionString));
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();
builder.Services.AddScoped<IImageQueueService, ImageQueueService>();

// ── API ───────────────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

// Allow large file uploads
builder.WebHost.ConfigureKestrel(o =>
    o.Limits.MaxRequestBodySize = 512 * 1024 * 1024); // 512 MB

// ── Problem Details (RFC 7807) ─────────────────────────────────────────────────
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, context, ct) =>
    {
        var httpContextAccessor = context.ApplicationServices.GetService<IHttpContextAccessor>();
        var request = httpContextAccessor?.HttpContext?.Request;
        if (request is not null)
            document.Servers = [new OpenApiServer { Url = $"{request.Scheme}://{request.Host}" }];
        return Task.CompletedTask;
    });
});

var app = builder.Build();

// ── Middleware ────────────────────────────────────────────────────────────────
app.UseExceptionHandler();
app.UseStatusCodePages();

app.MapOpenApi();
app.MapScalarApiReference(options =>
{
    options.Title = "Azure Blob Storage API";
    options.Theme = ScalarTheme.Saturn;
    options.DefaultHttpClient = new(ScalarTarget.CSharp, ScalarClient.HttpClient);
});

app.MapControllers();
app.Run();
