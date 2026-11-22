using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <inheritdoc />
public sealed class KurinDirectory : IKurinDirectory
{
    private readonly IUnitOfWork _unitOfWork;

    public KurinDirectory(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetGroupNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Groups.GetAllAsync(kurinKey, cancellationToken))
            .ToDictionary(group => group.GroupKey, group => group.Name);

    public async Task<IReadOnlyDictionary<Guid, GroupSummaryModel>> GetGroupsAsync(IReadOnlyCollection<Guid> groupKeys, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Groups.GetByKeysIncludingDissolvedAsync(groupKeys, cancellationToken))
            .ToDictionary(group => group.GroupKey, group => new GroupSummaryModel(group.GroupKey, group.KurinKey, group.Name));

    public async Task<KurinTaskArchivePolicyModel?> GetTaskArchivePolicyAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken) is { } kurin
            ? new KurinTaskArchivePolicyModel(kurin.TaskAutoArchiveAfterDays, kurin.TaskArchivePurgeAfterDays)
            : null;

    public async Task<IReadOnlyDictionary<LeadershipRole, string>?> GetRoleNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken) is { } kurin
            ? KurinRoleRules.Read(kurin.RoleNames)
            : null;

    public async Task<bool> HasGroupsAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken) is not { } kurin
            || !KurinBranchSetRules.IsSenior(kurin.Branch);

    public async Task<bool> IsScoreEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken))?.IsScoreEnabled ?? true;

    public async Task<IReadOnlyCollection<MinorCardSharingModel>> GetMinorCardSharingAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default)
        => (await _unitOfWork.KurinCardSharing.GetForKurinsAsync(kurinKeys, cancellationToken))
            .Select(s => new MinorCardSharingModel(s.KurinKey, s.MinorsMayShare, s.MinorFields, s.MinorsMayLink))
            .ToList();
}
