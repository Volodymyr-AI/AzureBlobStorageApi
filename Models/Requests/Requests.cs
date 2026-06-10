using System.ComponentModel.DataAnnotations;

namespace AzureBlobStorage.Api.Models.Requests;

public record CreateContainerRequest(
    [Required] string Name,
    bool PublicAccess = false,
    IDictionary<string, string>? Metadata = null
);

public record GenerateSasTokenRequest(
    [Required] string BlobName,
    int ExpiresInMinutes = 60,
    string Permissions = "r"   // r=read, w=write, d=delete, l=list
);
