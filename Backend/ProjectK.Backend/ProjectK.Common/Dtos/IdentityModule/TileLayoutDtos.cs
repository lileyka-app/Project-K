namespace ProjectK.Common.Dtos.IdentityModule;

public record TileLayoutDto(
    string BoardKey,
    IReadOnlyList<string> TileKeys,
    IReadOnlyList<string> HiddenTileKeys,
    int SchemaVersion,
    DateTime UpdatedAtUtc);

public record SaveTileLayoutRequest(IReadOnlyList<string> TileKeys, IReadOnlyList<string>? HiddenTileKeys = null, int SchemaVersion = 1);
