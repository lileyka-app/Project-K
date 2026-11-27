using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Resolves <see cref="ArchiveScopeModel"/>. The archive is read in the kurin the session acts in
/// and nowhere else, like the journal; a group-scoped grant with no гурток led reaches nothing.
/// </summary>
internal sealed class ArchiveScopeService
{
    private readonly ICurrentUserContext _currentUser;
    private readonly ICurrentPermissions _permissions;
    private readonly IResourceScopeReader _scopeReader;
    private readonly ICurrentMember _currentMember;

    public ArchiveScopeService(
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

    public async Task<ArchiveScopeModel?> ResolveAsync(Guid kurinKey, ResourceAction action, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != kurinKey || _currentUser.UserId is not { } userKey)
        {
            return null;
        }

        var scope = await _permissions.WidestScopeAsync(ResourceType.KurinArchive, action, cancellationToken);
        if (scope is not (Scope.KurinWide or Scope.OwnGroups))
        {
            return null;
        }

        var self = (await _currentMember.FindAsync(cancellationToken))?.MemberKey;
        if (scope == Scope.KurinWide)
        {
            return new ArchiveScopeModel(true, new HashSet<Guid>(), self);
        }

        var led = await _scopeReader.GetLedGroupKeysAsync(userKey, kurinKey, cancellationToken);
        return led.Count == 0 ? null : new ArchiveScopeModel(false, led.ToHashSet(), self);
    }
}
