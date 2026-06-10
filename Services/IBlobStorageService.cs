using AzureBlobStorage.Api.Models.Requests;
using AzureBlobStorage.Api.Models.Responses;

namespace AzureBlobStorage.Api.Services;

public interface IBlobStorageService
{
    // Containers
    Task<IReadOnlyList<ContainerResponse>> ListContainersAsync(CancellationToken ct = default);
    Task<ContainerResponse> CreateContainerAsync(CreateContainerRequest request, CancellationToken ct = default);
    Task DeleteContainerAsync(string containerName, CancellationToken ct = default);

    // Blobs
    Task<PagedBlobResponse> ListBlobsAsync(
        string containerName,
        string? prefix = null,
        int pageSize = 20,
        string? continuationToken = null,
        CancellationToken ct = default);

    Task<UploadBlobResponse> UploadBlobAsync(
        string containerName,
        string blobName,
        Stream content,
        string contentType,
        IDictionary<string, string>? metadata = null,
        bool overwrite = true,
        CancellationToken ct = default);

    Task<(Stream Content, string ContentType, string FileName)> DownloadBlobAsync(
        string containerName,
        string blobName,
        CancellationToken ct = default);

    Task<BlobResponse> GetBlobPropertiesAsync(
        string containerName,
        string blobName,
        CancellationToken ct = default);

    Task DeleteBlobAsync(string containerName, string blobName, CancellationToken ct = default);

    Task<BlobResponse> SetBlobMetadataAsync(
        string containerName,
        string blobName,
        IDictionary<string, string> metadata,
        CancellationToken ct = default);

    Task<SasTokenResponse> GenerateSasTokenAsync(
        string containerName,
        GenerateSasTokenRequest request,
        CancellationToken ct = default);
}
