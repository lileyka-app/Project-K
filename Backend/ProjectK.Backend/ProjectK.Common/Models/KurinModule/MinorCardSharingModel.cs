using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>What a kurin lets its people under 18 do with their card: share it, which parts, and whether by a permanent link.</summary>
public sealed record MinorCardSharingModel(Guid KurinKey, bool MayShare, CardField Fields, bool MayLink);
