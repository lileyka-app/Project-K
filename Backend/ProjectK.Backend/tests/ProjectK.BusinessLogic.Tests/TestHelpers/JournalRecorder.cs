using Moq;
using ProjectK.BusinessLogic.Modules.JournalModule.Services;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Entities.JournalModule;
using ProjectK.Common.Models.JournalModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// The real journal — actor, subject and redaction worked out by <see cref="KurinJournalService"/> — with the
/// write caught in a list instead of a database, and the people it names held here.
/// </summary>
internal sealed class JournalRecorder : IKurinJournalEntryRepository
{
    private readonly List<KurinMemberModel> _people = [];
    private readonly Mock<IUnitOfWork> _reader = new();

    public JournalRecorder(ICurrentUserContext user, CurrentMemberService? actors = null)
    {
        Placements.Setup(x => x.GetMembersInKurinAsync(It.IsAny<Guid>(), It.IsAny<MemberSelectionModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid kurinKey, MemberSelectionModel selection, CancellationToken _) =>
                _people.Where(p => p.KurinKey == kurinKey && selection.MemberKeys.Contains(p.MemberKey)).ToList());
        Placements.Setup(x => x.FindInLatestKurinAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid memberKey, CancellationToken _) => _people.FirstOrDefault(p => p.MemberKey == memberKey));
        People.Setup(x => x.FindAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid memberKey, CancellationToken _) => _people.FirstOrDefault(p => p.MemberKey == memberKey)?.Person);
        People.Setup(x => x.FindByAccountAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid userKey, CancellationToken _) => _people.FirstOrDefault(p => p.UserKey == userKey)?.Person);

        Actors = actors ?? new CurrentMemberService(user, People.Object, Mock.Of<IMembershipDirectory>());
        _reader.Setup(x => x.KurinJournalEntries).Returns(this);
        _reader.Setup(x => x.KurinJournal).Returns(() => new RecordedJournal(this));
        Audit = new BusinessLogic.Modules.JournalModule.JournalModule(new KurinJournalService(Actors, user, People.Object, Placements.Object, _reader.Object));
    }

    /// <summary>What reached the writer, in order.</summary>
    public List<KurinJournalEntry> Entries { get; } = [];

    /// <summary>The directory the journal names people from.</summary>
    public Mock<IMemberModule> People { get; } = new();

    /// <summary>The directory the journal places people from: their kurin and гурток.</summary>
    public Mock<IMembershipDirectory> Placements { get; } = new();

    public CurrentMemberService Actors { get; }

    public IJournalModule Audit { get; }

    /// <summary>Someone the journal can name: their kurin and гурток as they stand now.</summary>
    public JournalRecorder Knows(Guid memberKey, Guid kurinKey, Guid? groupKey, string firstName, string lastName, Guid? userKey = null)
    {
        _people.Add(KurinPeople.Of(memberKey, userKey, kurinKey, groupKey, firstName, lastName, $"{memberKey:N}@example.com", null));
        return this;
    }

    public void Add(KurinJournalEntry entry) => Entries.Add(entry);

    /// <summary>Every key set a handler asked the journal about, one per read.</summary>
    public List<IReadOnlyCollection<Guid>> SubjectReads { get; } = [];

    /// <summary>The journal's unit of work: writes land in <see cref="Entries"/>, reads come back from them.</summary>
    public IUnitOfWork Reader => _reader.Object;

    /// <summary>Lets <paramref name="unitOfWork"/> write to and read back this journal, for a handler that takes one unit of work.</summary>
    public JournalRecorder Serves(Mock<IUnitOfWork> unitOfWork)
    {
        unitOfWork.SetupGet(x => x.KurinJournalEntries).Returns(this);
        unitOfWork.SetupGet(x => x.KurinJournal).Returns(() => new RecordedJournal(this));
        return this;
    }


    private sealed class RecordedJournal(JournalRecorder recorder) : IKurinJournalRepository
    {
        public Task<IReadOnlyList<KurinJournalEntry>> ReadAsync(
            KurinJournalFilterModel filter, int skip, int take, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<KurinJournalEntry>>(recorder.Entries
                .Where(entry => entry.KurinKey == filter.KurinKey)
                .OrderByDescending(entry => entry.OccurredAtUtc)
                .Skip(skip)
                .Take(take)
                .ToList());

        public Task<IReadOnlyList<KurinJournalEntry>> GetForSubjectsAsync(
            IReadOnlyCollection<Guid> subjectKeys, CancellationToken cancellationToken = default)
        {
            recorder.SubjectReads.Add(subjectKeys.ToList());
            return Task.FromResult<IReadOnlyList<KurinJournalEntry>>(recorder.Entries
                .Where(entry => subjectKeys.Contains(entry.SubjectKey))
                .OrderBy(entry => entry.OccurredAtUtc)
                .ToList());
        }
    }
}
