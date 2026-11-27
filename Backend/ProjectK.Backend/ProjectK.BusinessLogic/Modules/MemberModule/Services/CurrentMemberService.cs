using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Services;

/// <inheritdoc />
/// <remarks>Scoped: the cache lives as long as the request.</remarks>
internal sealed class CurrentMemberService : ICurrentMember
{
    private readonly ICurrentUserContext _currentUser;
    private readonly IMemberModule _members;
    private readonly IMembershipDirectory _memberships;

    private bool _personRead;
    private MemberSummaryModel? _person;
    private JournalAuthorModel? _actor;

    public CurrentMemberService(ICurrentUserContext currentUser, IMemberModule members, IMembershipDirectory memberships)
    {
        _currentUser = currentUser;
        _members = members;
        _memberships = memberships;
    }

    public Guid? UserKey => _currentUser.UserId;

    public async Task<MemberSummaryModel?> FindAsync(CancellationToken cancellationToken = default)
    {
        if (_personRead)
        {
            return _person;
        }

        _person = UserKey is { } userKey
            ? await _members.FindByAccountAsync(userKey, cancellationToken)
            : null;
        _personRead = true;
        return _person;
    }

    public async Task<Guid?> MemberKeyAsync(CancellationToken cancellationToken = default)
        => UserKey is { } userKey && userKey != Guid.Empty
            ? (await FindAsync(cancellationToken))?.MemberKey
            : null;

    public async Task<CurrentMemberModel?> ReadMemberAsync(CancellationToken cancellationToken = default)
    {
        if (UserKey is not { } userKey || await FindAsync(cancellationToken) is not { } person)
        {
            return null;
        }

        var levels = (await _members.GetLevelsAsync(person.MemberKey, cancellationToken)).ToList();
        var memberships = (await _memberships.GetCurrentForAccountAsync(userKey, cancellationToken))
            .OrderBy(m => m.KurinNumber)
            .ToList();
        var born = await _members.GetDateOfBirthAsync(person.MemberKey, cancellationToken);

        return new CurrentMemberModel(userKey, person, levels, memberships, born);
    }

    /// <inheritdoc />
    /// <remarks>
    /// The name is looked up rather than taken from the token, which carries only <c>sub</c>, the
    /// address and the roles. It used to be <c>UserId.ToString()</c> — so every signature and every
    /// вмілість event recorded a guid where a name belongs, and the screens dutifully printed it.
    /// </remarks>
    public async Task<JournalAuthorModel> AuthorAsync(CancellationToken cancellationToken = default)
    {
        if (_actor is not null)
        {
            return _actor;
        }

        _actor = new JournalAuthorModel(UserKey, await AuthorNameAsync(cancellationToken), ActorRole());
        return _actor;
    }

    /// <summary>
    /// The person's name, or a marker saying whose record could not be named. The markers are
    /// deliberate and readable as markers — a bare guid in the same slot reads as a name that went
    /// wrong, which is exactly the confusion this used to cause.
    /// </summary>
    private async Task<string?> AuthorNameAsync(CancellationToken cancellationToken)
    {
        if (UserKey is not { } userKey)
        {
            return null;
        }

        var actor = await FindAsync(cancellationToken);
        if (actor is null)
        {
            return $"user:{userKey}";
        }

        return string.IsNullOrWhiteSpace(actor.FullName)
            ? $"member:{actor.MemberKey} / user:{userKey}"
            : actor.FullName;
    }

    /// <summary>
    /// The office recorded: admin, otherwise the one that actually authorised the action — the
    /// widest <c>Member:Update</c> scope among the offices held — and the bare baseline when none
    /// does. Ties break by name so the same user is always recorded the same way; this used to take
    /// whichever office the identity store happened to return first.
    /// </summary>
    private string ActorRole()
    {
        if (_currentUser.IsInRole(SystemRoleRules.Admin))
        {
            return SystemRoleRules.Admin;
        }

        var office = (_currentUser.Roles ?? [])
            .Where(role => !string.Equals(role, SystemRoleRules.Member, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(role => RolePermissionRules.WidestScope(
                RolePermissionRules.Resolve(new[] { role }),
                ResourceType.Member,
                ResourceAction.Update) ?? default)
            .ThenBy(role => role, StringComparer.Ordinal)
            .FirstOrDefault();

        return office ?? SystemRoleRules.Member;
    }
}
