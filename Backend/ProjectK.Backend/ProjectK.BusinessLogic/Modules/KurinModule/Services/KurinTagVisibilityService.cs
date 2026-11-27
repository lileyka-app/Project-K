using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>Whose tags the viewer sees, and the kurin's tag switches. See <c>KurinTagVisibility</c>.</summary>
internal interface IKurinTagVisibilityService
{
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
}

/// <summary>
/// Whose tags the viewer sees: the kurin's switch first, then <see cref="KurinCapability.SeeTags"/>
/// reaching the whole kurin or the гуртки they lead, and their own tags when the kurin shows people
/// theirs. Whoever may manage tags sees them all. Every read that hands tags out goes through here.
/// </summary>
internal sealed class KurinTagVisibilityService : IKurinTagVisibilityService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserContext _currentUser;
    private readonly IIdentityModule _identity;
    private readonly IBackendCacheService _cache;

    public KurinTagVisibilityService(
        IUnitOfWork unitOfWork,
        ICurrentUserContext currentUser,
        IIdentityModule permissions,
        IBackendCacheService cache)
    {
        _unitOfWork = unitOfWork;
        _currentUser = currentUser;
        _identity = permissions;
        _cache = cache;
    }

    /// <summary>The kurin's switches with its defaults filled in; null when there is no such kurin.</summary>
    public async Task<KurinTagSettingsStateModel?> SettingsAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
        if (kurin is null)
        {
            return null;
        }

        var stored = await _unitOfWork.KurinTags.GetSettingsAsync(kurinKey, cancellationToken);
        var byDefault = KurinTagRules.EnabledByDefault(kurin.Branch);
        return new KurinTagSettingsStateModel(stored?.Enabled ?? byDefault, byDefault, stored?.OwnTagsVisible ?? true);
    }

    /// <summary>
    /// Whether the viewer may define and put on tags in <paramref name="kurinKey"/>: the kurin they act
    /// in, or any kurin for an admin outside all of them.
    /// </summary>
    public async Task<bool> CanManageAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        if (IsUnscopedAdmin())
        {
            return true;
        }

        return _currentUser.KurinKey == kurinKey
            && await _identity.GetCapabilityScopeAsync(KurinCapability.ManageTags, cancellationToken) == CapabilityScope.Kurin;
    }

    /// <summary>
    /// Fills <see cref="MemberDto.TagKeys"/> of people seen in <paramref name="kurinKey"/> with
    /// the tags the viewer may see, in one read. Leaves them empty in a kurin with tags off. An empty
    /// <paramref name="kurinKey"/> is the kurin the viewer acts in — a гурток's list knows no other.
    /// </summary>
    public async Task FillAsync(Guid kurinKey, IReadOnlyCollection<MemberDto> rows, CancellationToken cancellationToken = default)
    {
        foreach (var row in rows)
        {
            row.TagKeys = [];
        }

        if (kurinKey == Guid.Empty)
        {
            kurinKey = _currentUser.KurinKey ?? Guid.Empty;
        }

        if (rows.Count == 0 || kurinKey == Guid.Empty)
        {
            return;
        }

        var settings = await SettingsAsync(kurinKey, cancellationToken);
        if (settings is not { Enabled: true })
        {
            return;
        }

        var shows = await ViewerAsync(kurinKey, settings.OwnTagsVisible, cancellationToken);
        var visibleRows = rows.Where(row => shows(row.UserKey, row.GroupKey == Guid.Empty ? null : row.GroupKey)).ToList();
        if (visibleRows.Count == 0)
        {
            return;
        }

        var assignments = await _unitOfWork.KurinTags.GetAssignmentsAsync(
            kurinKey,
            visibleRows.Select(row => row.MemberKey).Distinct().ToList(),
            cancellationToken);
        var byMember = assignments.ToLookup(a => a.MemberKey, a => a.KurinTagKey);
        foreach (var row in visibleRows)
        {
            row.TagKeys = [.. byMember[row.MemberKey]];
        }
    }

    public async Task<Func<Guid?, Guid?, bool>> ShowsTagsOfAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var settings = await SettingsAsync(kurinKey, cancellationToken);
        return settings is { Enabled: true }
            ? await ViewerAsync(kurinKey, settings.OwnTagsVisible, cancellationToken)
            : (_, _) => false;
    }

    public async Task<CapabilityScope> CarrierScopeAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        if ((await SettingsAsync(kurinKey, cancellationToken))?.Enabled != true)
        {
            return CapabilityScope.None;
        }

        if (await CanManageAsync(kurinKey, cancellationToken))
        {
            return CapabilityScope.Kurin;
        }

        return _currentUser.KurinKey == kurinKey
            ? await _identity.GetCapabilityScopeAsync(KurinCapability.SeeTags, cancellationToken)
            : CapabilityScope.None;
    }

    // Who the viewer sees tags on, as a test of (account, гурток) of the person.
    private async Task<Func<Guid?, Guid?, bool>> ViewerAsync(Guid kurinKey, bool ownVisible, CancellationToken cancellationToken)
    {
        if (await CanManageAsync(kurinKey, cancellationToken))
        {
            return (_, _) => true;
        }

        var viewer = _currentUser.UserId;
        bool IsSelf(Guid? userKey) => ownVisible && userKey.HasValue && userKey == viewer;

        if (_currentUser.KurinKey != kurinKey || viewer is null)
        {
            return (userKey, _) => IsSelf(userKey);
        }

        switch (await _identity.GetCapabilityScopeAsync(KurinCapability.SeeTags, cancellationToken))
        {
            case CapabilityScope.Kurin:
                return (_, _) => true;

            case CapabilityScope.OwnGroup:
                var ledGroups = await _cache.GetOrCreateAsync(
                    BackendCacheRules.MentorScopeReads,
                    $"ledgroups:kurin:{kurinKey}",
                    token => _identity.GetLedGroupKeysAsync(viewer.Value, kurinKey, token),
                    cancellationToken,
                    CacheScopeContextModel.From(_currentUser));
                return (userKey, groupKey) => IsSelf(userKey) || (groupKey.HasValue && ledGroups.Contains(groupKey.Value));

            default:
                return (userKey, _) => IsSelf(userKey);
        }
    }

    private bool IsUnscopedAdmin() => _currentUser.IsInRole(SystemRoleRules.Admin) && _currentUser.KurinKey is null;
}
