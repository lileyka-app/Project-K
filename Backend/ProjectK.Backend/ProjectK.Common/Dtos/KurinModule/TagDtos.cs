namespace ProjectK.Common.Dtos.KurinModule;

/// <summary>A tag of the kurin.</summary>
/// <param name="KurinTagKey"></param>
/// <param name="Name"></param>
/// <param name="ColorHex"></param>
/// <param name="MemberCount">How many people carry it; null for whoever may not manage tags.</param>
public sealed record KurinTagDto(Guid KurinTagKey, string Name, string ColorHex, int? MemberCount);

/// <summary>
/// The kurin's tags as the viewer may use them. With tags off the list is empty, and the client
/// shows tags nowhere.
/// </summary>
/// <param name="Enabled">Whether the kurin uses tags.</param>
/// <param name="CanManage">Whether the viewer may define tags and put them on people.</param>
/// <param name="MaxPerMember">How many tags one person may carry.</param>
/// <param name="Palette">The colours a tag may take.</param>
/// <param name="Tags"></param>
public sealed record KurinTagsDto(
    bool Enabled,
    bool CanManage,
    int MaxPerMember,
    IReadOnlyList<string> Palette,
    IReadOnlyList<KurinTagDto> Tags);

/// <summary>The kurin's tag switches, as the settings page shows them.</summary>
/// <param name="Enabled">Whether the kurin uses tags now.</param>
/// <param name="EnabledByDefault">What the kurin would have if it had never chosen: on in a senior kurin.</param>
/// <param name="OwnTagsVisible">Whether a person sees the tags on themselves.</param>
public sealed record KurinTagSettingsDto(bool Enabled, bool EnabledByDefault, bool OwnTagsVisible);

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/tag-settings</c>.</summary>
public class SetKurinTagSettingsRequest
{
    public bool Enabled { get; set; }
    public bool OwnTagsVisible { get; set; } = true;
}

/// <summary>Body of <c>PUT api/member/{memberKey}/tags</c>: every tag the person should carry now.</summary>
public class SetMemberTagsRequest
{
    public List<Guid> TagKeys { get; set; } = [];

    /// <summary>
    /// Whose tags: only an administrator who has not chosen a kurin names it. Anyone acting in a kurin
    /// sets that kurin's tags, whatever is sent here.
    /// </summary>
    public Guid? KurinKey { get; set; }
}

/// <summary>Body of <c>PUT api/kurin/{kurinKey}/tags/{tagKey}/members</c>: everyone who should carry it now.</summary>
public class SetTagMembersRequest
{
    public List<Guid> MemberKeys { get; set; } = [];
}

/// <summary>Body of creating or renaming a tag.</summary>
public class UpsertKurinTagRequest
{
    public string Name { get; set; } = string.Empty;

    /// <summary>One of the palette's colours.</summary>
    public string ColorHex { get; set; } = string.Empty;
}
