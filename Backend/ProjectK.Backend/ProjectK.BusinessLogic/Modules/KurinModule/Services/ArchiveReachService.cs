using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Resolves <see cref="ArchiveReachModel"/>. The archive is read in the kurin the session acts in
/// and nowhere else, like the journal; a group-scoped grant with no гурток led reaches nothing.
/// </summary>
internal sealed class ArchiveReachService
{
    private readonly ICurrentUserContext _currentUser;
    private readonly ICurrentPermissions _permissions;
    private readonly IResourceScopeReader _scopeReader;
    private readonly ICurrentMember _currentMember;

    public ArchiveReachService(
        ICurrentUserContext currentUser,
        ICurrentPermissions permissions,
        IUnitOfWork unitOfWork,
        ICurrentMember currentMember,
        IResourceScopeReader scopeReader)
    {
        _currentUser = currentUser;
        _permissions = permissions;
        _scopeReader = scopeReader;
        _currentMember = currentMember;
    }

    public async Task<ArchiveReachModel?> ResolveAsync(Guid kurinKey, ResourceAction action, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != kurinKey || _currentUser.UserId is not { } userKey)
        {
            return null;
        }

        var scope = await _permissions.WidestScopeAsync(ResourceType.KurinArchive, action, cancellationToken);
        if (scope is not (AccessScope.KurinWide or AccessScope.OwnGroups))
        {
            return null;
        }

        var self = (await _currentMember.FindAsync(cancellationToken))?.MemberKey;
        if (scope == AccessScope.KurinWide)
        {
            return new ArchiveReachModel(true, new HashSet<Guid>(), self);
        }

        var led = await _scopeReader.GetLedGroupKeysAsync(userKey, kurinKey, cancellationToken);
        return led.Count == 0 ? null : new ArchiveReachModel(false, led.ToHashSet(), self);
    }
}
