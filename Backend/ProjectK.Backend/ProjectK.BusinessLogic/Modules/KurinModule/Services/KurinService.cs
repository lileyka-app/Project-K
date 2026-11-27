using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// What the kurin module tells others about the kurin itself and its гуртки. Tags have their own door,
/// <see cref="IKurinTagService"/>.
/// </summary>
internal interface IKurinService
{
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
}

/// <inheritdoc />
internal sealed class KurinService : IKurinService
{
    private readonly IUnitOfWork _unitOfWork;

    public KurinService(IUnitOfWork unitOfWork)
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

    public async Task<IReadOnlyDictionary<OfficeRole, string>?> GetRoleNamesAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken) is { } kurin
            ? KurinRoleRules.Read(kurin.RoleNames)
            : null;

    public async Task<bool> HasGroupsAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken) is not { } kurin
            || !KurinUladSetRules.IsSenior(kurin.Branch);

    public async Task<bool> IsScoreEnabledAsync(Guid kurinKey, CancellationToken cancellationToken = default)
        => (await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken))?.IsScoreEnabled ?? true;

    public async Task<IReadOnlyCollection<MinorCardSharingModel>> GetMinorCardSharingAsync(IReadOnlyCollection<Guid> kurinKeys, CancellationToken cancellationToken = default)
        => (await _unitOfWork.KurinCardSharing.GetForKurinsAsync(kurinKeys, cancellationToken))
            .Select(s => new MinorCardSharingModel(s.KurinKey, s.MinorsMayShare, s.MinorFields, s.MinorsMayLink))
            .ToList();
}
