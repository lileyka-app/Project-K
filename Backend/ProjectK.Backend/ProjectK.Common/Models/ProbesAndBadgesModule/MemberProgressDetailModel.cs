namespace ProjectK.Common.Models.ProbesAndBadgesModule;

/// <summary>
/// Everything the звіт куреня prints about one person's progress: the проби as far as they went
/// and the вмілості confirmed. Only what is printed — a draft or a rejected вмілість
/// is not in it.
/// </summary>
public sealed record MemberProgressDetailModel(
    IReadOnlyList<ProbeProgressDetailModel> Probes,
    IReadOnlyList<BadgeConfirmedDetailModel> ConfirmedBadges)
{
    public static MemberProgressDetailModel Empty { get; } = new([], []);
}
