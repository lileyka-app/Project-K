namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>An image downloaded from the catalogue.</summary>
public sealed record CatalogImageModel(byte[] Content, string ContentType);
