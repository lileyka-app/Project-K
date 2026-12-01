using ProjectK.Common.Contracts.Shared;

namespace ProjectK.Common.Events.KurinModule;

/// <summary>
/// Someone turned on the danger zone of a kurin's archive, where records are deleted for good.
/// The rest of the kurin's leadership hears of it.
/// </summary>
public sealed record ArchiveDangerZoneEntered(Guid KurinKey, string ActorName, Guid ActorUserKey) : IDomainEvent;

/// <summary>
/// A гурток is dissolved at <paramref name="DissolvedAtUtc"/>. Published before the dissolution is
/// saved, so whoever keeps anything tied to the гурток closes it on the same unit of work and it commits
/// with the dissolution.
/// </summary>
public sealed record GroupDissolved(Guid KurinKey, Guid GroupKey, DateTime DissolvedAtUtc) : IDomainEvent;
