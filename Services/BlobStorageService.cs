using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using AzureBlobStorage.Api.Models.Requests;
using AzureBlobStorage.Api.Models.Responses;

namespace AzureBlobStorage.Api.Services;

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _serviceClient;

    public BlobStorageService(BlobServiceClient serviceClient)
    {
        _serviceClient = serviceClient;
    }

    // ─── Containers ────────────────────────────────────────────────────────────

    public async Task<IReadOnlyList<ContainerResponse>> ListContainersAsync(CancellationToken ct = default)
    {
        var result = new List<ContainerResponse>();

        await foreach (var item in _serviceClient.GetBlobContainersAsync(
            BlobContainerTraits.Metadata, cancellationToken: ct))
        {
            result.Add(new ContainerResponse(
                item.Name,
                item.Properties.LastModified,
                item.Properties.Metadata ?? new Dictionary<string, string>()
            ));
        }

        return result;
    }

    public async Task<ContainerResponse> CreateContainerAsync(
        CreateContainerRequest request, CancellationToken ct = default)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(request.Name);

        var accessType = request.PublicAccess
            ? PublicAccessType.Blob
            : PublicAccessType.None;

        await containerClient.CreateIfNotExistsAsync(accessType, request.Metadata, ct);

        var props = await containerClient.GetPropertiesAsync(cancellationToken: ct);

        return new ContainerResponse(
            request.Name,
            props.Value.LastModified,
            props.Value.Metadata
        );
    }

    public async Task DeleteContainerAsync(string containerName, CancellationToken ct = default)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(containerName);
        await containerClient.DeleteIfExistsAsync(cancellationToken: ct);
    }

    // ─── Blobs ─────────────────────────────────────────────────────────────────

    public async Task<PagedBlobResponse> ListBlobsAsync(
        string containerName,
        string? prefix = null,
        int pageSize = 20,
        string? continuationToken = null,
        CancellationToken ct = default)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(containerName);
        var items = new List<BlobResponse>();

        var page = containerClient
            .GetBlobsAsync(BlobTraits.Metadata, prefix: prefix, cancellationToken: ct)
            .AsPages(continuationToken, pageSize);

        await foreach (var azurePage in page.WithCancellation(ct))
        {
            foreach (var blob in azurePage.Values)
            {
                items.Add(MapToResponse(blob));
            }

            return new PagedBlobResponse(
                items,
                azurePage.ContinuationToken,
                !string.IsNullOrEmpty(azurePage.ContinuationToken)
            );
        }

        return new PagedBlobResponse(items, null, false);
    }

    public async Task<UploadBlobResponse> UploadBlobAsync(
        string containerName,
        string blobName,
        Stream content,
        string contentType,
        IDictionary<string, string>? metadata = null,
        bool overwrite = true,
        CancellationToken ct = default)
    {
        var containerClient = _serviceClient.GetBlobContainerClient(containerName);
        await containerClient.CreateIfNotExistsAsync(cancellationToken: ct);

        var blobClient = containerClient.GetBlobClient(blobName);

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType },
            Metadata = metadata as IDictionary<string, string>
        };

        var response = await blobClient.UploadAsync(content, options, ct);

        return new UploadBlobResponse(
            blobName,
            containerName,
            blobClient.Uri.ToString(),
            content.Length,
            contentType,
            response.Value.ETag.ToString()
        );
    }

    public async Task<(Stream Content, string ContentType, string FileName)> DownloadBlobAsync(
        string containerName,
        string blobName,
        CancellationToken ct = default)
    {
        var blobClient = _serviceClient
            .GetBlobContainerClient(containerName)
            .GetBlobClient(blobName);

        var download = await blobClient.DownloadStreamingAsync(cancellationToken: ct);

        var contentType = download.Value.Details.ContentType ?? "application/octet-stream";
        var fileName = Path.GetFileName(blobName);

        return (download.Value.Content, contentType, fileName);
    }

    public async Task<BlobResponse> GetBlobPropertiesAsync(
        string containerName,
        string blobName,
        CancellationToken ct = default)
    {
        var blobClient = _serviceClient
            .GetBlobContainerClient(containerName)
            .GetBlobClient(blobName);

        var props = await blobClient.GetPropertiesAsync(cancellationToken: ct);
        var p = props.Value;

        return new BlobResponse(
            blobName,
            p.ContentLength,
            p.ContentType,
            p.LastModified,
            p.Metadata,
            p.ETag.ToString()
        );
    }

    public async Task DeleteBlobAsync(
        string containerName,
        string blobName,
        CancellationToken ct = default)
    {
        var blobClient = _serviceClient
            .GetBlobContainerClient(containerName)
            .GetBlobClient(blobName);

        await blobClient.DeleteIfExistsAsync(
            DeleteSnapshotsOption.IncludeSnapshots,
            cancellationToken: ct);
    }

    public async Task<BlobResponse> SetBlobMetadataAsync(
        string containerName,
        string blobName,
        IDictionary<string, string> metadata,
        CancellationToken ct = default)
    {
        var blobClient = _serviceClient
            .GetBlobContainerClient(containerName)
            .GetBlobClient(blobName);

        await blobClient.SetMetadataAsync(metadata, cancellationToken: ct);

        return await GetBlobPropertiesAsync(containerName, blobName, ct);
    }

    public Task<SasTokenResponse> GenerateSasTokenAsync(
        string containerName,
        GenerateSasTokenRequest request,
        CancellationToken ct = default)
    {
        var blobClient = _serviceClient
            .GetBlobContainerClient(containerName)
            .GetBlobClient(request.BlobName);

        if (!blobClient.CanGenerateSasUri)
            throw new InvalidOperationException(
                "SAS generation requires StorageSharedKeyCredential or StorageAccountSasPermissions. " +
                "Connection string credentials are needed (not Azure AD / Managed Identity).");

        var permissions = ParseSasPermissions(request.Permissions);
        var expiresOn = DateTimeOffset.UtcNow.AddMinutes(request.ExpiresInMinutes);

        var sasUri = blobClient.GenerateSasUri(permissions, expiresOn);

        return Task.FromResult(new SasTokenResponse(
            request.BlobName,
            containerName,
            sasUri.ToString(),
            expiresOn,
            request.Permissions
        ));
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────

    private static BlobResponse MapToResponse(BlobItem blob) => new(
        blob.Name,
        blob.Properties.ContentLength,
        blob.Properties.ContentType,
        blob.Properties.LastModified,
        blob.Metadata ?? new Dictionary<string, string>(),
        blob.Properties.ETag?.ToString()
    );

    private static BlobSasPermissions ParseSasPermissions(string permissions)
    {
        BlobSasPermissions result = 0;
        foreach (var c in permissions.ToLowerInvariant())
        {
            result |= c switch
            {
                'r' => BlobSasPermissions.Read,
                'w' => BlobSasPermissions.Write,
                'd' => BlobSasPermissions.Delete,
                'l' => BlobSasPermissions.List,
                'a' => BlobSasPermissions.Add,
                'c' => BlobSasPermissions.Create,
                _   => (BlobSasPermissions)0
            };
        }
        return result;
    }
}
