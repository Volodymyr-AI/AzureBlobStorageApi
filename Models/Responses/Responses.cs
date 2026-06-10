namespace AzureBlobStorage.Api.Models.Responses;

public record ContainerResponse(
    string Name,
    DateTimeOffset? LastModified,
    IDictionary<string, string> Metadata
);

public record BlobResponse(
    string Name,
    long? SizeBytes,
    string? ContentType,
    DateTimeOffset? LastModified,
    IDictionary<string, string> Metadata,
    string? ETag
);

public record PagedBlobResponse(
    IReadOnlyList<BlobResponse> Items,
    string? NextContinuationToken,
    bool HasMore
);

public record UploadBlobResponse(
    string Name,
    string ContainerName,
    string Uri,
    long SizeBytes,
    string ContentType,
    string ETag
);

public record SasTokenResponse(
    string BlobName,
    string ContainerName,
    string SasUri,
    DateTimeOffset ExpiresOn,
    string Permissions
);
