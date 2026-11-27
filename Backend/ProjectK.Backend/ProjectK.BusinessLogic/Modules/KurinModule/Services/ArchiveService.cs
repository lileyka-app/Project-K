using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.JournalModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Services;

/// <summary>
/// Who reaches the archive and how far, and the danger zone every deletion from it passes. The archive
/// is read in the kurin the session acts in and nowhere else, like the journal; a group-scoped grant with
/// no гурток led reaches nothing. A deletion goes through only with the right to delete across the kurin
/// and a live zone of the caller's own, issued under the account's current security stamp; one deletion
/// is counted off on the way out, and the zone that has none left ends there and then.
/// </summary>
internal sealed class ArchiveService
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);
    public const int Deletions = 10;

    private readonly ICurrentUserContext _currentUser;
    private readonly IIdentityModule _identity;
    private readonly ICurrentMember _currentMember;
    private readonly ArchiveDangerZoneStoreService _zones;
    private readonly IJwtService _jwt;
    private readonly IJournalModule _audit;
    private readonly TimeProvider _time;

    public ArchiveService(
        ICurrentUserContext currentUser,
        IIdentityModule identity,
        ICurrentMember currentMember,
        ArchiveDangerZoneStoreService zones,
        IJwtService jwt,
        IJournalModule audit,
        TimeProvider time)
    {
        _currentUser = currentUser;
        _identity = identity;
        _currentMember = currentMember;
        _zones = zones;
        _jwt = jwt;
        _audit = audit;
        _time = time;
    }

    /// <summary>A deletion let through: how far the caller reaches and the zone it is counted off.</summary>
    public sealed record Pass(ArchiveScopeModel Reach, ArchiveDangerZoneEntryModel Zone);

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    /// <summary>
    /// The journal entry for a zone entered, refused or ended: about the account, in the kurin, with
    /// the one detail that says how — <c>method</c> on the way in, <c>reason</c> on the way out.
    /// </summary>
    public static KurinJournalEntryModel JournalEntry(string action, Guid userKey, Guid kurinKey, string field, string value)
        => new(JournalArea.Archive, action, userKey, "Небезпечний режим", Changes: JournalChangeRules.Added((field, value)), KurinKey: kurinKey);

    public static ServiceResult<ArchiveDeletionDto> Closed() =>
        ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Forbidden, KurinErrors.DangerZoneClosed, "The danger zone is off.");

    /// <summary>How far the caller reaches into the kurin's archive for <paramref name="action"/>, or null.</summary>
    public async Task<ArchiveScopeModel?> ReachAsync(Guid kurinKey, ResourceAction action, CancellationToken cancellationToken)
    {
        if (_currentUser.KurinKey != kurinKey || _currentUser.UserId is not { } userKey)
        {
            return null;
        }

        var scope = await _identity.WidestScopeAsync(ResourceType.KurinArchive, action, cancellationToken);
        if (scope is not (Scope.KurinWide or Scope.OwnGroups))
        {
            return null;
        }

        var self = (await _currentMember.FindAsync(cancellationToken))?.MemberKey;
        if (scope == Scope.KurinWide)
        {
            return new ArchiveScopeModel(true, new HashSet<Guid>(), self);
        }

        var led = await _identity.GetLedGroupKeysAsync(userKey, kurinKey, cancellationToken);
        return led.Count == 0 ? null : new ArchiveScopeModel(false, led.ToHashSet(), self);
    }

    /// <summary>Opens a zone for the caller in the kurin, ending any they had open there.</summary>
    public (string Ticket, ArchiveDangerZoneEntryModel Entry) OpenZone(Guid userKey, Guid kurinKey, string securityStamp)
    {
        var entry = new ArchiveDangerZoneEntryModel(Guid.NewGuid(), userKey, kurinKey, Now.Add(Lifetime), Deletions);
        _zones.Open(entry, Now);
        return (_jwt.GenerateArchiveDangerTicket(userKey, kurinKey, entry.TicketId, securityStamp, entry.ExpiresUtc), entry);
    }

    /// <summary>The caller's live zone in this kurin the ticket stands for, or null.</summary>
    public async Task<ArchiveDangerZoneEntryModel?> CheckZoneAsync(string? ticket, Guid kurinKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(ticket)
            || _jwt.ReadArchiveDangerTicket(ticket) is not { } read
            || read.UserId != _currentUser.UserId
            || read.KurinKey != kurinKey
            || _currentUser.KurinKey != kurinKey
            || _zones.Find(read.TicketId) is not { } entry
            || entry.UserKey != read.UserId
            || entry.ExpiresUtc <= Now
            || entry.DeletionsLeft <= 0)
        {
            return null;
        }

        return await _identity.GetSecurityStampAsync(read.UserId, cancellationToken) == read.SecurityStamp
            ? entry
            : null;
    }

    /// <summary>Ends the caller's zone in the kurin; whether it had run out of time, or null when there was none.</summary>
    public bool? CloseZone(Guid userKey, Guid kurinKey) =>
        _zones.Close(userKey, kurinKey) is { } closed ? closed.ExpiresUtc <= Now : null;

    /// <summary>The pass for a deletion, or why there is none.</summary>
    public async Task<(Pass? Pass, ServiceResult<ArchiveDeletionDto>? Refusal)> PassAsync(Guid kurinKey, string? ticket, CancellationToken cancellationToken)
    {
        if (await ReachAsync(kurinKey, ResourceAction.Delete, cancellationToken) is not { KurinWide: true } reach)
        {
            return (null, ServiceResult<ArchiveDeletionDto>.Failure(ResultType.Forbidden, KurinErrors.ArchiveOutOfReach, "Only the Звʼязковий deletes from the archive."));
        }

        return await CheckZoneAsync(ticket, kurinKey, cancellationToken) is { } zone
            ? (new Pass(reach, zone), null)
            : (null, Closed());
    }

    /// <summary>Counts the deletion off; null when the zone closed under the request.</summary>
    public async Task<int?> SpendAsync(Pass pass, Guid kurinKey, CancellationToken cancellationToken)
    {
        if (_zones.Spend(pass.Zone.TicketId, Now) is not { } left)
        {
            return null;
        }

        if (left == 0 && _currentUser.UserId is { } userKey && CloseZone(userKey, kurinKey) is not null)
        {
            await _audit.RecordAsync(
                JournalEntry(JournalActionRules.Archive.DangerZoneEnded, userKey, kurinKey, "reason", "spent"),
                cancellationToken);
        }

        return left;
    }
}
