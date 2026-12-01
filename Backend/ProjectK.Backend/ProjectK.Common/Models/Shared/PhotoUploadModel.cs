namespace ProjectK.Common.Models.Shared;

/// <summary>A stored file: its blob, a read link, and how many bytes it takes in storage after re-encoding.</summary>
public sealed record PhotoUploadModel(string BlobName, string Url, long Bytes = 0);
