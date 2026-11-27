using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;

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
