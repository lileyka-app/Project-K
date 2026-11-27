using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.Common.Contracts.KurinModule;

/// <summary>
/// The kurin's door: every question another module may ask of the kurin — memberships, offices, tags
/// and their visibility, the kurin itself, probe editions and a new kurin's founder. Nothing else reads
/// the kurin's tables.
/// </summary>
public interface IKurinModule
{
    /// <summary>
    /// Every kurin this person has belonged to, current first and then by when they joined. Past
    /// memberships are included: leaving a kurin does not remove it from a person's history.
    /// </summary>
    Task<IReadOnlyCollection<MembershipDto>> GetForMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default);

    /// <summary>The same for several people in one read, by member; someone with none is absent.</summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetForMembersAsync(
        IReadOnlyCollection<Guid> memberKeys,
        CancellationToken cancellationToken = default);

    /// <summary>How many, without reading them.</summary>
    Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The kurins a person stands in now, each once, the one joined most recently first; read without
    /// the rest of the membership. Where one kurin has to stand for the person, it is the first.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetCurrentKurinKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>Everyone who stands in a kurin now, each placed by their membership there, in one read.</summary>
    Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Some of a kurin's people, as they stand in it: the members, гуртки and accounts the
    /// selection names, in one read. For a page that labels a few people out of the whole kurin.
    /// </summary>
    Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(
        Guid kurinKey,
        MemberSelectionModel selection,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// A person as the kurin they joined most recently holds them, among those they stand in now —
    /// where one kurin has to stand for the person. One read. Null when they stand nowhere, or do not exist.
    /// </summary>
    Task<KurinMemberModel?> FindInLatestKurinAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// A person as their youth programme's kurin holds them: the УПЮ kurin they joined most recently
    /// among those they stand in now, or — standing in no УПЮ kurin — the one they joined most recently
    /// at all. Where проби and вмілості are filed, which гурток's probe edition applies and which край's
    /// offer counts. One read. Null when they stand nowhere, or do not exist.
    /// </summary>
    Task<KurinMemberModel?> FindInYouthKurinAsync(Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>The same for the person behind an account.</summary>
    Task<KurinMemberModel?> FindInLatestKurinByAccountAsync(Guid userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The person behind an account as this kurin holds them: their гурток here, not in the kurin
    /// they joined last. Null when they do not stand in it. For anything asked about one kurin.
    /// </summary>
    Task<KurinMemberModel?> FindInKurinByAccountAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The kurins an account may currently act in. Asked by the access layer, so it is answered from
    /// the account key that memberships carry and never by way of the person behind it.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetKurinKeysForAccountAsync(
        Guid userKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The same, named — what an account is shown when it has to choose which kurin to act in.
    /// </summary>
    Task<IReadOnlyCollection<MembershipDto>> GetCurrentForAccountAsync(
        Guid userKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for a whole list of accounts, in one read. An account that stands nowhere is absent
    /// from the result rather than present with an empty list.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetCurrentForAccountsAsync(
        IReadOnlyCollection<Guid> userKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The accounts currently standing in a kurin. Asked where the subject is the account and not
    /// the person behind it: a beta seat cap counts who can sign in.
    /// </summary>
    Task<IReadOnlyCollection<Guid>> GetAccountKeysInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// How many people belong to a kurin now — every current membership, whether or not the
    /// person has an account.
    /// </summary>
    Task<int> CountCurrentInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for a list of kurins in one read, by kurin. A kurin nobody belongs to is absent
    /// rather than present with zero.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, int>> CountCurrentInKurinsAsync(
        IReadOnlyCollection<Guid> kurinKeys,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every membership the kurin has had, current and closed — what the dues module charges from.
    /// </summary>
    Task<IReadOnlyCollection<KurinMembershipModel>> GetInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The kurin's people with an account, as pickable entries named by the first office each holds
    /// here. Used where the caller has to choose a person — assigning a mentor, addressing a notice.
    /// The photo stays a blob name for the caller to sign.
    /// </summary>
    Task<IReadOnlyCollection<MemberLookupDto>> GetLookupByKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The offices this account currently holds inside one kurin. An office of another kurin, or one
    /// held under a membership that has since ended, is not among them. Running a гурток of the
    /// kurin as виховник counts as the КВ's Виховник (<c>MentorOfficeRules</c>).
    /// </summary>
    Task<IReadOnlyCollection<OfficeModel>> GetForAccountInKurinAsync(
        Guid userKey,
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Every office a person has held, in any kurin, current and ended, as their card shows it: the
    /// role, its провід's type, the гурток it was held in and that гурток's kurin.
    /// </summary>
    Task<IReadOnlyList<OfficeDto>> GetHeldByMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default);

    /// <summary>The проводи and the КВ a person currently sits in, by their keys.</summary>
    Task<IReadOnlyList<Guid>> GetLeadershipKeysForMemberAsync(
        Guid memberKey,
        CancellationToken cancellationToken = default);

    /// <summary>Every провід and КВ of a kurin: the курінний and the КВ by the kurin, a гуртковий by its гурток.</summary>
    Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipsInKurinAsync(
        Guid kurinKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// The member keys of those who currently hold an office in each of these проводи, in one call; a
    /// провід nobody holds now answers with an empty list.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHolderMemberKeysAsync(
        IReadOnlyCollection<Guid> leadershipKeys,
        CancellationToken cancellationToken = default);

    /// <summary>The accounts of those who currently hold an office in this провід.</summary>
    Task<IReadOnlyList<Guid>> GetHolderAccountKeysAsync(
        Guid leadershipKey,
        CancellationToken cancellationToken = default);

    /// <summary>The kurin's гуртки by key, with their names; empty when there is no such kurin.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The гуртки with these keys, by key, wherever they are; dissolved ones too, since a person's
    /// history still names the гурток they led. A key with no гурток is left out.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, GroupSummaryModel>> GetGroupsAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default);

    /// <summary>How long the kurin's done tasks stay on the board and its archive is kept; null when there is no such kurin.</summary>
    Task<KurinTaskArchivePolicyModel?> GetTaskArchivePolicyAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's own names for its roles, every role named; null when there is no such kurin.</summary>
    Task<IReadOnlyDictionary<OfficeRole, string>?> GetRoleNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Whether the kurin has гуртки: every kurin but a senior one; true for a kurin there is no record of.</summary>
    Task<bool> HasGroupsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Whether the kurin keeps точкування on; true for a kurin there is no record of, as every kurin did before the switch.</summary>
    Task<bool> IsScoreEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>What each of these kurins lets its minors do with their card; a kurin that never said is absent.</summary>
    Task<IReadOnlyCollection<MinorCardSharingModel>> GetMinorCardSharingAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default);

    /// <summary>Whether the kurin has tags on, its default filled in; false when there is no such kurin.</summary>
    Task<bool> IsEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// How far the current viewer sees tags on others in the kurin: the whole kurin for whoever manages
    /// them, otherwise the kurin's <c>SeeTags</c> row; nobody while tags are off. One's own tags are not
    /// counted here.
    /// </summary>
    Task<CapabilityScope> GetCarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags, by name, whether tags are on or not.</summary>
    Task<IReadOnlyList<KurinTagSummaryModel>> GetTagsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>The kurin's tags one person carries now.</summary>
    Task<IReadOnlyList<Guid>> GetTagKeysOfMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Everyone carrying each of these tags who is in its kurin now, by tag; a tag nobody carries maps
    /// to an empty list.
    /// </summary>
    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetCarriersAsync(
        IReadOnlyCollection<Guid> kurinTagKeys,
        CancellationToken cancellationToken = default);

    /// <summary>The kurin's switches with its defaults filled in; null when there is no such kurin.</summary>
    Task<KurinTagSettingsStateModel?> SettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Whether the viewer may define and put on tags in the kurin.</summary>
    Task<bool> CanManageAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Whether the viewer may see the tags on a person with this account and гурток — the one rule every
    /// read that names tags or their carriers goes by. Always false in a kurin with tags off.
    /// </summary>
    Task<Func<Guid?, Guid?, bool>> ShowsTagsOfAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// How far the viewer sees tags on others: the whole kurin for whoever manages them, otherwise the
    /// kurin's <c>SeeTags</c> row; nobody while tags are off. One's own tags are not counted here.
    /// </summary>
    Task<CapabilityScope> CarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>Fills the tags the viewer may see on people seen in the kurin.</summary>
    Task FillAsync(Guid kurinKey, IReadOnlyCollection<MemberDto> rows, CancellationToken cancellationToken = default);

    /// <summary>
    /// The edition chosen by the гурток the person currently stands in within that kurin; null for
    /// the unnamed edition, and when they stand in no гурток.
    /// </summary>
    Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Takes the person into the kurin they founded. Joining rather than placing: someone who
    /// already belongs to a kurin keeps it and founds the new one alongside.
    /// </summary>
    Task JoinFoundedKurinAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Seats the person as the kurin's Зв'язковий from today. The office sync grants the role.
    /// </summary>
    Task SeatFounderAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default);

    /// <summary>ступені in the viewer's kurin waiting for them to confirm; empty when nothing is theirs to do.</summary>
    Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default);
}
