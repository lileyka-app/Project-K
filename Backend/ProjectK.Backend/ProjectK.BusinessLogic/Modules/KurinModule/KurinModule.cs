using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule;

/// <summary>The kurin's door: answers every face of <see cref="IKurinModule"/> through the module's own services.</summary>
/// <remarks>
/// Each service is resolved on first use: the identity door asks this one about offices, and this one asks
/// it about rights, so building every service with the door would close a cycle.
/// </remarks>
internal sealed class KurinModule(
    Lazy<IKurinService> kurins,
    Lazy<IKurinTagService> tags,
    Lazy<IKurinTagVisibilityService> tagVisibility,
    Lazy<IMembershipService> memberships,
    Lazy<IOfficeService> offices,
    Lazy<IGroupProbeEditionService> probeEditions,
    Lazy<IKurinFounderService> founders,
    Lazy<PlastLevelDutyService> duties)
    : IKurinModule
{
    public Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        kurins.Value.GetGroupNamesAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, GroupSummaryModel>> GetGroupsAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default) =>
        kurins.Value.GetGroupsAsync(groupKeys, cancellationToken);

    public Task<KurinTaskArchivePolicyModel?> GetTaskArchivePolicyAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        kurins.Value.GetTaskArchivePolicyAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<OfficeRole, string>?> GetRoleNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        kurins.Value.GetRoleNamesAsync(kurinKey, cancellationToken);

    public Task<bool> HasGroupsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        kurins.Value.HasGroupsAsync(kurinKey, cancellationToken);

    public Task<bool> IsScoreEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        kurins.Value.IsScoreEnabledAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<MinorCardSharingModel>> GetMinorCardSharingAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default) =>
        kurins.Value.GetMinorCardSharingAsync(kurinKeys, cancellationToken);

    public Task<bool> IsEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tags.Value.IsEnabledAsync(kurinKey, cancellationToken);

    public Task<CapabilityScope> GetCarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tags.Value.GetCarrierScopeAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyList<KurinTagSummaryModel>> GetTagsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tags.Value.GetTagsAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetTagKeysOfMemberAsync(Guid kurinKey, Guid memberKey, CancellationToken cancellationToken = default) =>
        tags.Value.GetTagKeysOfMemberAsync(kurinKey, memberKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetCarriersAsync(IReadOnlyCollection<Guid> kurinTagKeys, CancellationToken cancellationToken = default) =>
        tags.Value.GetCarriersAsync(kurinTagKeys, cancellationToken);

    public Task<KurinTagSettingsStateModel?> SettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tagVisibility.Value.SettingsAsync(kurinKey, cancellationToken);

    public Task<bool> CanManageAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tagVisibility.Value.CanManageAsync(kurinKey, cancellationToken);

    public Task<Func<Guid?, Guid?, bool>> ShowsTagsOfAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tagVisibility.Value.ShowsTagsOfAsync(kurinKey, cancellationToken);

    public Task<CapabilityScope> CarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        tagVisibility.Value.CarrierScopeAsync(kurinKey, cancellationToken);

    public Task FillAsync(Guid kurinKey, IReadOnlyCollection<MemberDto> rows, CancellationToken cancellationToken = default) =>
        tagVisibility.Value.FillAsync(kurinKey, rows, cancellationToken);

    public Task<IReadOnlyCollection<MembershipDto>> GetForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetForMembersAsync(IReadOnlyCollection<Guid> memberKeys, CancellationToken cancellationToken = default) =>
        memberships.Value.GetForMembersAsync(memberKeys, cancellationToken);

    public Task<int> CountForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        memberships.Value.CountForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetCurrentKurinKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetCurrentKurinKeysForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetMembersInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<KurinMemberModel>> GetMembersInKurinAsync(Guid kurinKey, MemberSelectionModel selection, CancellationToken cancellationToken = default) =>
        memberships.Value.GetMembersInKurinAsync(kurinKey, selection, cancellationToken);

    public Task<KurinMemberModel?> FindInLatestKurinAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        memberships.Value.FindInLatestKurinAsync(memberKey, cancellationToken);

    public Task<KurinMemberModel?> FindInYouthKurinAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        memberships.Value.FindInYouthKurinAsync(memberKey, cancellationToken);

    public Task<KurinMemberModel?> FindInLatestKurinByAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        memberships.Value.FindInLatestKurinByAccountAsync(userKey, cancellationToken);

    public Task<KurinMemberModel?> FindInKurinByAccountAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.FindInKurinByAccountAsync(userKey, kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetKurinKeysForAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetKurinKeysForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyCollection<MembershipDto>> GetCurrentForAccountAsync(Guid userKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetCurrentForAccountAsync(userKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<MembershipDto>>> GetCurrentForAccountsAsync(IReadOnlyCollection<Guid> userKeys, CancellationToken cancellationToken = default) =>
        memberships.Value.GetCurrentForAccountsAsync(userKeys, cancellationToken);

    public Task<IReadOnlyCollection<Guid>> GetAccountKeysInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetAccountKeysInKurinAsync(kurinKey, cancellationToken);

    public Task<int> CountCurrentInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.CountCurrentInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, int>> CountCurrentInKurinsAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default) =>
        memberships.Value.CountCurrentInKurinsAsync(kurinKeys, cancellationToken);

    public Task<IReadOnlyCollection<KurinMembershipModel>> GetInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<MemberLookupDto>> GetLookupByKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        memberships.Value.GetLookupByKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyCollection<OfficeModel>> GetForAccountInKurinAsync(Guid userKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        offices.Value.GetForAccountInKurinAsync(userKey, kurinKey, cancellationToken);

    public Task<IReadOnlyList<OfficeDto>> GetHeldByMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        offices.Value.GetHeldByMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetLeadershipKeysForMemberAsync(Guid memberKey, CancellationToken cancellationToken = default) =>
        offices.Value.GetLeadershipKeysForMemberAsync(memberKey, cancellationToken);

    public Task<IReadOnlyList<LeadershipRefModel>> GetLeadershipsInKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default) =>
        offices.Value.GetLeadershipsInKurinAsync(kurinKey, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Guid>>> GetHolderMemberKeysAsync(IReadOnlyCollection<Guid> leadershipKeys, CancellationToken cancellationToken = default) =>
        offices.Value.GetHolderMemberKeysAsync(leadershipKeys, cancellationToken);

    public Task<IReadOnlyList<Guid>> GetHolderAccountKeysAsync(Guid leadershipKey, CancellationToken cancellationToken = default) =>
        offices.Value.GetHolderAccountKeysAsync(leadershipKey, cancellationToken);

    public Task<string?> ForMemberAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        probeEditions.Value.ForMemberAsync(memberKey, kurinKey, cancellationToken);

    public Task JoinFoundedKurinAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        founders.Value.JoinFoundedKurinAsync(memberKey, kurinKey, cancellationToken);

    public Task SeatFounderAsync(Guid memberKey, Guid kurinKey, CancellationToken cancellationToken = default) =>
        founders.Value.SeatFounderAsync(memberKey, kurinKey, cancellationToken);

    public Task<IReadOnlyList<PendingDutyModel>> GetDutiesAsync(DutyViewerModel viewer, CancellationToken cancellationToken = default) =>
        duties.Value.GetDutiesAsync(viewer, cancellationToken);
}
