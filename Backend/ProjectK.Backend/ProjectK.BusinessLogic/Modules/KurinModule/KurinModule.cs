using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule;

/// <summary>The kurin's door: answers every face of <see cref="IKurinModule"/> through the module's own services.</summary>
/// <remarks>
/// Each face is also registered on its own service, so a consumer that holds one face never reaches
/// the door; the door is the whole, and the module's <see cref="IDutySource"/> until «Справи» ask
/// each module's door instead (ARCH phase 7).
/// </remarks>
internal sealed class KurinModule : IKurinModule, IDutySource
{
    private readonly IKurinDirectory _kurins;
    private readonly IKurinTagDirectory _tags;
    private readonly IKurinTagVisibility _tagVisibility;
    private readonly IMembershipDirectory _memberships;
    private readonly IOfficeDirectory _offices;
    private readonly IGroupProbeEditions _probeEditions;
    private readonly IKurinFounderWriter _founders;
    private readonly PlastLevelDutyService _duties;

    public KurinModule(
        IKurinDirectory kurins,
        IKurinTagDirectory tags,
        IKurinTagVisibility tagVisibility,
        IMembershipDirectory memberships,
        IOfficeDirectory offices,
        IGroupProbeEditions probeEditions,
        IKurinFounderWriter founders,
        PlastLevelDutyService duties)
    {
        _kurins = kurins;
        _tags = tags;
        _tagVisibility = tagVisibility;
        _memberships = memberships;
        _offices = offices;
        _probeEditions = probeEditions;
        _founders = founders;
        _duties = duties;
    }

    public Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _kurins.GetGroupNamesAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, GroupSummaryModel>> GetGroupsAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default) =>
        _kurins.GetGroupsAsync(groupKeys, cancellationToken);

    public Task<KurinTaskArchivePolicyModel?> GetTaskArchivePolicyAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _kurins.GetTaskArchivePolicyAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<LeadershipRole, string>?> GetRoleNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _kurins.GetRoleNamesAsync(kurinKey, cancellationToken);

    public Task<bool> HasGroupsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _kurins.HasGroupsAsync(kurinKey, cancellationToken);

    public Task<bool> IsScoreEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _kurins.IsScoreEnabledAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<MinorCardSharingModel>> GetMinorCardSharingAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default) =>
        _kurins.GetMinorCardSharingAsync(kurinKeys, cancellationToken);

    public Task<bool> IsEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tags.IsEnabledAsync(kurinKey, cancellationToken);

    public Task<CapabilityReach> GetCarrierReachAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tags.GetCarrierReachAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyList<KurinTagSummaryModel>> GetTagsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tags.GetTagsAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetTagKeysOfMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default) =>
        _tags.GetTagKeysOfMemberAsync(kurinKey, memberKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetCarriersAsync(IReadOnlyCollection<Guid> kurinTagKeys, CancellationToken cancellationToken = default) =>
        _tags.GetCarriersAsync(kurinTagKeys, cancellationToken);

    public Task<KurinTagSettingsStateModel?> SettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tagVisibility.SettingsAsync(kurinKey, cancellationToken);

    public Task<bool> CanManageAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tagVisibility.CanManageAsync(kurinKey, cancellationToken);

    public Task<Func<Guid?, Guid?, bool>> ShowsTagsOfAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tagVisibility.ShowsTagsOfAsync(kurinKey, cancellationToken);

    public Task<CapabilityReach> CarrierReachAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _tagVisibility.CarrierReachAsync(kurinKey, cancellationToken);

    public Task FillAsync(Guid kurinKey, IReadOnlyCollection<MemberDto> rows, CancellationToken cancellationToken = default) =>
        _tagVisibility.FillAsync(kurinKey, rows, cancellationToken);

    public Task<IReadOnlyCollection<MembershipDto>> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _memberships.GetForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        _memberships.GetForMembersAsync(memberKeys, cancellationToken);

    public Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _memberships.CountForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetCurrentKurinKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _memberships.GetCurrentKurinKeysForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<KurinPersonModel>> GetPeopleInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.GetPeopleInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<KurinPersonModel>> GetPeopleInKurinAsync(Guid kurinKey, MemberSelectionModel selection, CancellationToken cancellationToken = default) =>
        _memberships.GetPeopleInKurinAsync(kurinKey, selection, cancellationToken);

    public Task<KurinPersonModel?> FindInLatestKurinAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _memberships.FindInLatestKurinAsync(memberKey, cancellationToken);

    public Task<KurinPersonModel?> FindInYouthKurinAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _memberships.FindInYouthKurinAsync(memberKey, cancellationToken);

    public Task<KurinPersonModel?> FindInLatestKurinByAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _memberships.FindInLatestKurinByAccountAsync(userKey, cancellationToken);

    public Task<KurinPersonModel?> FindInKurinByAccountAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.FindInKurinByAccountAsync(userKey, kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetKurinKeysForAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _memberships.GetKurinKeysForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyCollection<MembershipDto>> GetCurrentForAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        _memberships.GetCurrentForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetCurrentForAccountsAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken = default) =>
        _memberships.GetCurrentForAccountsAsync(userKeys, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetAccountKeysInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.GetAccountKeysInKurinAsync(kurinKey, cancellationToken);

    public Task<int> CountCurrentInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.CountCurrentInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, int>> CountCurrentInKurinsAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default) =>
        _memberships.CountCurrentInKurinsAsync(kurinKeys, cancellationToken);

    public Task<IReadOnlyCollection<KurinMembershipModel>> GetInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.GetInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberLookupDto>> GetLookupByKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _memberships.GetLookupByKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberOfficeModel>> GetForAccountInKurinAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _offices.GetForAccountInKurinAsync(userKey, kurinKey, cancellationToken);

    public Task<IReadOnlyList<LeadershipHistoryDto>> GetHeldByMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _offices.GetHeldByMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetLeadershipKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        _offices.GetLeadershipKeysForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipsInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        _offices.GetLeadershipsInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHolderMemberKeysAsync(IReadOnlyCollection<Guid> leadershipKeys, CancellationToken cancellationToken = default) =>
        _offices.GetHolderMemberKeysAsync(leadershipKeys, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetHolderAccountKeysAsync(Guid leadershipKey, CancellationToken cancellationToken = default) =>
        _offices.GetHolderAccountKeysAsync(leadershipKey, cancellationToken);

    public Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _probeEditions.ForMemberAsync(memberKey, kurinKey, cancellationToken);

    public Task JoinFoundedKurinAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _founders.JoinFoundedKurinAsync(memberKey, kurinKey, cancellationToken);

    public Task SeatFounderAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        _founders.SeatFounderAsync(memberKey, kurinKey, cancellationToken);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        _duties.GetDutiesAsync(viewer, cancellationToken);
}
