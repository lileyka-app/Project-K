namespace ProjectK.Infrastructure.Integrations.Blobs;

internal sealed record PreparedBlobUploadModel(byte[] ProcessedBytes, string FinalExtension, string ContentType);
