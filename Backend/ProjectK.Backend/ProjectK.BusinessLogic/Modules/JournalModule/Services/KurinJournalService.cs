using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Modules.JournalModule.Services;

/// <summary>
/// Stamps a journal entry — the kurin the request acts in, actor, time, the subject's name and
/// гурток as they are now — and puts it on the request's pending changes. An unscoped admin's
/// action is filed under the kurin of the person it is about. The actor comes from the request's
/// <see cref="ICurrentMember"/>, so it is the same one the handler signed with.
/// <para>
/// Private data is stripped here as well as in <c>AuditChangeRules</c>: a change built by hand still
/// cannot carry a phone number into the journal.
/// </para>
/// </summary>
internal sealed class KurinJournalService
{
    private readonly ICurrentMember _actors;
    private readonly ICurrentUserContext _currentUser;
    private readonly IMemberModule _members;
    private readonly IMembershipDirectory _memberships;
    private readonly IKurinJournalEntryRepository _writer;
    private readonly Dictionary<(Guid? KurinKey, Guid MemberKey), Subject> _subjects = new();

    public KurinJournalService(
        ICurrentMember actors,
        ICurrentUserContext currentUser,
        IMemberModule members,
        IMembershipDirectory memberships,
        IUnitOfWork audit)
    {
        _actors = actors;
        _currentUser = currentUser;
        _members = members;
        _memberships = memberships;
        _writer = audit.KurinJournalEntries;
    }

    public async Task RecordAsync(KurinJournalEntryModel record, CancellationToken cancellationToken = default)
    {
        var kurinKey = record.KurinKey ?? _currentUser.KurinKey;

        Subject? subject = null;
        if (record.SubjectMemberKey is { } memberKey)
        {
            subject = await DescribeAsync(kurinKey, memberKey, cancellationToken);
            kurinKey ??= subject.KurinKey;
        }

        // Nothing to file it under: an unscoped request about no one in particular.
        if (kurinKey is null)
        {
            return;
        }

        var actor = await _actors.AuthorAsync(cancellationToken);

        _writer.Add(new KurinJournalEntry
        {
            KurinKey = kurinKey.Value,
            OccurredAtUtc = DateTime.UtcNow,
            ActorUserKey = actor.UserKey,
            ActorName = Clip(actor.Name, KurinJournalEntry.NameMaxLength),
            ActorRole = Clip(actor.Role, KurinJournalEntry.RoleMaxLength) ?? string.Empty,
            Area = record.Area,
            Action = record.Action,
            SubjectMemberKey = record.SubjectMemberKey,
            SubjectMemberName = Clip(subject?.Name, KurinJournalEntry.NameMaxLength),
            SubjectGroupKey = subject?.GroupKey,
            SubjectKey = record.SubjectKey,
            SubjectLabel = Clip(record.SubjectLabel, KurinJournalEntry.LabelMaxLength) ?? string.Empty,
            Changes = (record.Changes ?? []).Select(change => change.Sanitized()).ToList(),
            Note = Clip(record.Note, KurinJournalEntry.NoteMaxLength)
        });
    }

    /// <summary>
    /// The person as they stand in the kurin now: their name and гурток. Someone no longer in it is
    /// still named, without a гурток. Kept for the request, since one action often records twice.
    /// </summary>
    private async Task<Subject> DescribeAsync(Guid? kurinKey, Guid memberKey, CancellationToken cancellationToken)
    {
        if (_subjects.TryGetValue((kurinKey, memberKey), out var known))
        {
            return known;
        }

        KurinMemberModel? standing = null;
        if (kurinKey is { } inKurin)
        {
            var found = await _memberships.GetMembersInKurinAsync(inKurin, new MemberSelectionModel([memberKey], [], []), cancellationToken);
            standing = found.FirstOrDefault(member => member.MemberKey == memberKey);
        }

        Subject subject;
        if (standing is not null)
        {
            subject = new Subject(standing.Person.FullName, standing.GroupKey, standing.KurinKey);
        }
        else if (await _memberships.FindInLatestKurinAsync(memberKey, cancellationToken) is { } latest)
        {
            subject = new Subject(latest.Person.FullName, null, latest.KurinKey);
        }
        else
        {
            // Someone who stands nowhere answers with an empty kurin rather than none, so an unscoped
            // entry about them is still written.
            var person = await _members.FindAsync(memberKey, cancellationToken);
            subject = new Subject(person?.FullName, null, person is null ? null : Guid.Empty);
        }

        _subjects[(kurinKey, memberKey)] = subject;
        return subject;
    }

    private static string? Clip(string? value, int maxLength) =>
        value is null || value.Length <= maxLength ? value : value[..maxLength];

    private sealed record Subject(string? Name, Guid? GroupKey, Guid? KurinKey);
}
