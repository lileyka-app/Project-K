using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The current request's <see cref="MemberFieldMaskModel"/>: what the caller may see of other people's
/// data under the policy of the kurin their token is scoped to. Worked out once per request.
/// </summary>
internal interface IMemberFieldAccessService
{
    /// <summary>The caller's mask.</summary>
    Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Builds the request's mask from <see cref="ICurrentPermissionsService.GetCapabilityScopeAsync"/> of each data group's
/// capability. The гуртки an own-group reach covers are the caller's led гуртки — their own
/// membership's гурток included, so for a юнак it is his own гурток — read through the same cache
/// the scope checks use.
/// </summary>
internal sealed class MemberFieldAccessService : IMemberFieldAccessService
{
    private readonly ICurrentUserContext _currentUser;
    private readonly ICurrentPermissionsService _permissions;
    private readonly ResourceScopeReadService _scopeReader;
    private readonly IBackendCacheService _cache;

    private MemberFieldMaskModel? _mask;

    public MemberFieldAccessService(
        ICurrentUserContext currentUser,
        ICurrentPermissionsService permissions,
        IUnitOfWork unitOfWork,
        IBackendCacheService cache)
    {
        _currentUser = currentUser;
        _permissions = permissions;
        _scopeReader = new ResourceScopeReadService(unitOfWork);
        _cache = cache;
    }

    public async Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default)
    {
        if (_mask is not null)
        {
            return _mask;
        }

        var reach = new Dictionary<MemberDataGroup, CapabilityScope>();
        foreach (var info in MemberDataFieldRules.All)
        {
            reach[info.Group] = await _permissions.GetCapabilityScopeAsync(info.Capability, cancellationToken);
        }

        IReadOnlyCollection<Guid> ownGroups = [];
        if (reach.ContainsValue(CapabilityScope.OwnGroup)
            && _currentUser.UserId is { } userKey
            && _currentUser.KurinKey is { } kurinKey)
        {
            ownGroups = await _cache.GetOrCreateAsync(
                BackendCacheRules.MentorScopeReads,
                $"ledgroups:kurin:{kurinKey}",
                token => _scopeReader.GetLedGroupKeysAsync(userKey, kurinKey, token),
                cancellationToken,
                CacheScopeContextModel.From(_currentUser));
        }

        _mask = new MemberFieldMaskModel(_currentUser.UserId, reach, ownGroups);
        return _mask;
    }
}
