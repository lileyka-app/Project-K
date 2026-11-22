namespace ProjectK.Infrastructure.Integrations.Blobs;

internal sealed record PreparedBlobUpload(byte[] ProcessedBytes, string FinalExtension, string ContentType);
