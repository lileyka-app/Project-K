using FluentAssertions;
using MediatR;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Import;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Membership;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.ImportHandlers;

/// <summary>
/// The import is exercised through a dry run, which is the same code path that writes — so what
/// these assert about a row is what would actually happen to it.
/// </summary>
public class ImportRosterHandlerTests
{
    private static readonly Guid KurinKey = Guid.NewGuid();
    private static readonly Guid GroupKey = Guid.NewGuid();

    private readonly Mock<IUnitOfWork> _kurinData = new();
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<IGroupRepository> _groups = new();
    private readonly Mock<IMemberModule> _members = new();
    private readonly Mock<IMemberModule> _people = new();
    private readonly Mock<ISender> _sender = new();
    private readonly ImportRosterCommandHandler _handler;

    private List<MemberIdentityModel> _knownPeople = [];
    private List<KurinMembershipModel> _peopleHere = [];
    private readonly Mock<IMembershipRepository> _memberships = new();

    public ImportRosterHandlerTests()
    {
        _kurins.Setup(r => r.GetByKeyAsync(KurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(2) { KurinKey = KurinKey });
        _groups.Setup(r => r.GetAllAsync(KurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<Group> { new("Ведмеді", KurinKey) { GroupKey = GroupKey } });
        _members.Setup(r => r.FindPossibleMatchesAsync(
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<IReadOnlyCollection<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _knownPeople);
        _memberships.Setup(r => r.GetRecordsInKurinAsync(KurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _peopleHere);
        _memberships.Setup(r => r.GetActiveForMemberAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _kurinData.Setup(u => u.Memberships).Returns(_memberships.Object);

        _kurinData.Setup(u => u.Kurins).Returns(_kurins.Object);
        _kurinData.Setup(u => u.Groups).Returns(_groups.Object);

        _sender.Setup(s => s.Send(It.IsAny<JoinKurinCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<Guid>(ResultType.Created, Guid.NewGuid()));

        _handler = new ImportRosterCommandHandler(_kurinData.Object, _members.Object, _people.Object, _sender.Object, new MembershipMoveService(_kurinData.Object, Mock.Of<IJournalModule>(), Mock.Of<IDomainEventPublisher>(), Mock.Of<IDuesModule>(), TimeProvider.System, _members.Object));
    }

    /// <summary>Прізвище, Ім'я, Дата народження, Ступінь, Дата ступеня, Гурток, Курінь, Пошта.</summary>
    private static readonly IReadOnlyList<RosterColumnMappingDto> FullMapping =
    [
        new(0, RosterField.LastName),
        new(1, RosterField.FirstName),
        new(2, RosterField.DateOfBirth),
        new(3, RosterField.PlastLevel),
        new(4, RosterField.PlastLevelDate),
        new(5, RosterField.GroupName),
        new(6, RosterField.KurinNumber),
        new(7, RosterField.Email)
    ];

    private static SheetRowDto Row(int number, params string[] cells) => new(number, cells);

    /// <summary>
    /// A senior kurin has no гуртки: a row needs none, goes into the kurin itself, and a гурток the
    /// file names opens nothing.
    /// </summary>
    [Fact]
    public async Task ASeniorKurin_TakesPeopleIntoTheKurin_WithoutGroups()
    {
        _kurins.Setup(r => r.GetByKeyAsync(KurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(5, Ulad.USP) { KurinKey = KurinKey });
        ImportedMemberModel? written = null;
        _people
            .Setup(p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()))
            .Callback<ImportedMemberModel, CancellationToken>((person, _) => written = person)
            .ReturnsAsync(Guid.NewGuid());
        _people
            .Setup(p => p.InviteImportedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MemberAccountInvitationModel>(ResultType.Success, new MemberAccountInvitationModel(Guid.NewGuid(), true)));

        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [
                    Row(2, "Петренко", "Іван", "01.01.1990", "ст. пл.", "01.05.2010", "Ведмеді", "5", "ivan@example.com"),
                    Row(3, "Коваль", "Марта", "02.02.1991", "ст. пл.", "01.05.2011", "", "5", "marta@example.com")
                ],
                FullMapping,
                CreateMissingGroups: true,
                DryRun: false),
            CancellationToken.None);

        report.Data!.Rows.Should().OnlyContain(row => row.Outcome == RosterImportOutcome.Created);
        report.Data.MissingGroups.Should().BeEmpty();
        written!.GroupKey.Should().BeNull();
        written.KurinKey.Should().Be(KurinKey);
        _groups.Verify(g => g.Create(It.IsAny<Group>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// A senior kurin takes no one known from a file the way «Переведення» would refuse: a юнак of a УПЮ
    /// kurin stays where they are, and someone with an account answers an invitation themself.
    /// </summary>
    [Theory]
    [InlineData(Ulad.UPYu, PlastLevel.Skob, "Людина ще в УПЮ.")]
    [InlineData(null, PlastLevel.Starshoplastun, "Людина вже є в Лілейці: запроси її в «Переходах».")]
    public async Task ASeniorKurin_DoesNotTakeAKnownPersonStraightFromAFile(Ulad? standsIn, PlastLevel level, string reason)
    {
        var memberKey = Guid.NewGuid();
        _kurins.Setup(r => r.GetByKeyAsync(KurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(5, Ulad.USP) { KurinKey = KurinKey });
        _knownPeople = [new MemberIdentityModel(memberKey, "Іван", "Петренко", "ivan@example.com", "0501112233", new DateOnly(2008, 1, 1))];
        _members.Setup(m => m.FindAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemberSummaryModel(memberKey, Guid.NewGuid(), "Іван", "Петренко", "ivan@example.com", null));
        _members.Setup(m => m.GetLevelsAsync(memberKey, It.IsAny<CancellationToken>())).ReturnsAsync([level]);
        _members.Setup(m => m.GetWaitingLevelsAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _memberships.Setup(r => r.GetRecordsForMemberAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(standsIn is { } branch
                ? [new MembershipDto(Guid.NewGuid(), Guid.NewGuid(), 12, branch, null, null, null, MembershipKind.Youth, DateTime.UtcNow, null)]
                : []);

        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [Row(2, "Петренко", "Іван", "01.01.2008", "ст. пл.", "01.05.2025", "", "5", "ivan@example.com")],
                FullMapping,
                CreateMissingGroups: false,
                DryRun: false),
            CancellationToken.None);

        report.Data!.Rows.Should().ContainSingle(row => row.Outcome == RosterImportOutcome.Rejected && row.Reason == reason);
        _sender.Verify(s => s.Send(It.IsAny<JoinKurinCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// Every imported person gets an account: the file is how a kurin brings its people in, and
    /// someone with no way to sign in is only half brought in. The dry run promises it, the real
    /// run does it, and a row without an address is rejected and says why.
    /// </summary>
    [Fact]
    public async Task ARowWithAnAddress_IsPromisedAnAccount_OnADryRun_AndOneWithoutIsRejected()
    {
        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [
                    Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com"),
                    Row(3, "Коваль", "Марта", "02.02.2011", "скоб", "22.04.2024", "Ведмеді", "2", "")
                ],
                FullMapping,
                CreateMissingGroups: false,
                DryRun: true),
            CancellationToken.None);

        report.Data!.InvitedCount.Should().Be(1);
        report.Data.Rows.Single(row => row.RowNumber == 2).AccountInvited.Should().BeTrue();
        var without = report.Data.Rows.Single(row => row.RowNumber == 3);
        without.Outcome.Should().Be(RosterImportOutcome.Rejected);
        without.AccountInvited.Should().BeFalse();
        without.Reason.Should().Contain("пошти");
        _people.Verify(p => p.InviteImportedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AConfirmedImport_OpensAnAccount_ForTheRowWithAnAddress()
    {
        var memberKey = Guid.NewGuid();
        _people
            .Setup(p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(memberKey);
        _people
            .Setup(p => p.InviteImportedAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MemberAccountInvitationModel>(ResultType.Success, new MemberAccountInvitationModel(Guid.NewGuid(), true)));

        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")],
                FullMapping,
                CreateMissingGroups: false,
                DryRun: false),
            CancellationToken.None);

        report.Data!.CreatedCount.Should().Be(1);
        report.Data.InvitedCount.Should().Be(1);
        _people.Verify(p => p.InviteImportedAsync(memberKey, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AConfirmedImport_NotesWhenTheAccountCouldNotBeOpened_ButKeepsThePerson()
    {
        _people
            .Setup(p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        _people
            .Setup(p => p.InviteImportedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MemberAccountInvitationModel>(ResultType.InternalServerError));

        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")],
                FullMapping,
                CreateMissingGroups: false,
                DryRun: false),
            CancellationToken.None);

        var row = report.Data!.Rows.Single();
        row.Outcome.Should().Be(RosterImportOutcome.Created);
        row.AccountInvited.Should().BeFalse();
        row.Reason.Should().Contain("акаунт");
    }

    private Task<ServiceResult<RosterImportReportDto>> RunAsync(
        IReadOnlyList<SheetRowDto> rows,
        bool createMissingGroups = false)
        => _handler.Handle(
            new ImportRosterCommand(KurinKey, rows, FullMapping, createMissingGroups, DryRun: true),
            CancellationToken.None);

    [Fact]
    public async Task ARowWithEverything_IsAPersonToCreate()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
        report.Data.RejectedCount.Should().Be(0);
    }

    /// <summary>
    /// The rule from IMPORT-01: a ступінь is an event, and without the day it happened it is not
    /// a fact the system will store. The row is rejected rather than half-imported.
    /// </summary>
    [Fact]
    public async Task ALevelWithoutItsDate_IsRejected()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "", "Ведмеді", "2", "ivan@example.com")]);

        var row = report.Data!.Rows.Single();
        row.Outcome.Should().Be(RosterImportOutcome.Rejected);
        row.Reason.Should().Contain("дати");
    }

    [Fact]
    public async Task ADateWithoutALevel_IsRejectedToo()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Rejected);
    }

    [Theory]
    [InlineData("Прізвище відсутнє", "", "Іван")]
    [InlineData("Ім'я відсутнє", "Петренко", "")]
    public async Task ARowWithoutAName_IsRejected(string _, string lastName, string firstName)
    {
        var report = await RunAsync([Row(2, lastName, firstName, "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Rejected);
    }

    [Fact]
    public async Task AGurtokTheKurinDoesNotHave_IsRejectedUnlessOpeningItWasAsked()
    {
        var rows = new[] { Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Соколи", "2", "ivan@example.com") };

        var refused = await RunAsync(rows);
        refused.Data!.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Rejected);
        refused.Data.MissingGroups.Should().ContainSingle().Which.Should().Be("Соколи");

        var allowed = await RunAsync(rows, createMissingGroups: true);
        allowed.Data!.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Created);
    }

    /// <summary>
    /// A person the system already knows is taken into the kurin, not opened a second time. This
    /// is what the person-centric model is for, and getting it wrong is how a roster becomes two
    /// of everyone.
    /// </summary>
    [Fact]
    public async Task SomeoneAlreadyInTheSystem_IsAttachedRatherThanDuplicated()
    {
        _knownPeople =
        [
            new MemberIdentityModel(Guid.NewGuid(), "Іван", "Петренко", "ivan@example.com", "0501112233", new DateOnly(2010, 1, 1))
        ];

        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.AttachedCount.Should().Be(1);
        report.Data.CreatedCount.Should().Be(0);
    }

    /// <summary>Someone who stands in another kurin is asked for through it, in «Переходи», not taken from a file.</summary>
    [Fact]
    public async Task SomeoneStandingInAnotherKurin_IsNotTakenFromAFile()
    {
        var memberKey = Guid.NewGuid();
        _knownPeople =
        [
            new MemberIdentityModel(memberKey, "Іван", "Петренко", "ivan@example.com", "0501112233", new DateOnly(2010, 1, 1))
        ];
        _memberships.Setup(r => r.GetActiveForMemberAsync(memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new Membership { MemberKey = memberKey, KurinKey = Guid.NewGuid(), Kind = MembershipKind.Youth }]);

        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.AttachedCount.Should().Be(0);
        report.Data.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Rejected);
        _sender.Verify(s => s.Send(It.IsAny<JoinKurinCommand>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>A name alone is not a match — one станиця can hold two Іван Петренки.</summary>
    [Fact]
    public async Task TheSameNameOnADifferentBirthday_IsADifferentPerson()
    {
        _knownPeople =
        [
            new MemberIdentityModel(Guid.NewGuid(), "Іван", "Петренко", "ivan@example.com", "0501112233", new DateOnly(2005, 6, 6))
        ];

        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan.jr@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
    }

    [Fact]
    public async Task SomeoneAlreadyInThisKurin_IsLeftAlone()
    {
        var memberKey = Guid.NewGuid();
        _knownPeople =
        [
            new MemberIdentityModel(memberKey, "Іван", "Петренко", "ivan@example.com", "0501112233", new DateOnly(2010, 1, 1))
        ];
        _peopleHere =
        [
            new KurinMembershipModel(Guid.NewGuid(), memberKey, GroupKey, MembershipKind.Youth, DateTime.UtcNow, null)
        ];

        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.AlreadyHereCount.Should().Be(1);
    }

    /// <summary>
    /// A roster written for another kurin still imports — the провід is warned, not stopped.
    /// Reports name the kurin in words as often as in numbers, and refusing on that would refuse
    /// most real files.
    /// </summary>
    /// <summary>
    /// The import lands in the kurin it was started from, so the file need not say which one;
    /// a blank kurin cell is neither a rejection nor a foreign-kurin warning.
    /// </summary>
    [Fact]
    public async Task ARowWithoutAKurin_IsImportedHere_WithoutAWarning()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "", "ivan@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
        report.Data.RejectedCount.Should().Be(0);
        report.Data.ForeignKurinRows.Should().BeEmpty();
    }

    [Fact]
    public async Task ARowNamingAnotherKurin_IsFlaggedButNotRefused()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "14", "ivan@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
        report.Data.ForeignKurinRows.Should().ContainSingle().Which.Should().Be(2);
    }

    /// <summary>Dates arrive in whatever the file used, including Excel's own day count.</summary>
    [Theory]
    [InlineData("2010-01-01")]
    [InlineData("01.01.2010")]
    [InlineData("1/1/2010")]
    [InlineData("40179")]
    public async Task ABirthdayIsRead_InEveryShapeARosterUses(string birthday)
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", birthday, "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
    }

    [Fact]
    public async Task ADateNobodyCouldRead_IsARejectionAndNotAGuess()
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "торік", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.Rows.Single().Outcome.Should().Be(RosterImportOutcome.Rejected);
    }

    /// <summary>
    /// Rosters say the ступінь in whatever words the person writing had to hand — and the
    /// likeliest roster of all is one pasted out of this app, which prints the short forms.
    /// «пл. уч.» and «пл. гетьм. скоб» were both unrecognised until a live import said so.
    /// </summary>
    [Theory]
    [InlineData("скоб")]
    [InlineData("Вірлиця")]
    [InlineData("розвідувачка")]
    [InlineData("учасник")]
    [InlineData("прихильниця")]
    [InlineData("пл. прих.")]
    [InlineData("пл. уч.")]
    [InlineData("пл. розв.")]
    [InlineData("пл. скоб")]
    [InlineData("пл. гетьм. скоб")]
    [InlineData("Гетьманський скоб")]
    [InlineData("ст. пл.")]
    [InlineData("пл. сен. пр.")]
    [InlineData("пл. сен. дов.")]
    [InlineData("пл. сен. кер.")]
    public async Task ALevelIsRecognised_InTheWordsRostersUse(string level)
    {
        var report = await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", level, "22.04.2024", "Ведмеді", "2", "ivan@example.com")]);

        report.Data!.CreatedCount.Should().Be(1);
    }

    [Fact]
    public async Task ADryRun_WritesNothing()
    {
        await RunAsync([Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Соколи", "2", "ivan@example.com")], createMissingGroups: true);

        _people.Verify(
            p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _sender.Verify(
            s => s.Send(It.IsAny<JoinKurinCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _groups.Verify(r => r.Create(It.IsAny<Group>(), It.IsAny<CancellationToken>()), Times.Never);
        _kurinData.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    /// <summary>
    /// The other half of the dry run: once confirmed, the гурток is opened and the person is
    /// written. Without this, "a dry run writes nothing" would also pass on an import that never
    /// wrote anything at all.
    /// </summary>
    [Fact]
    public async Task AConfirmedImport_OpensTheGurtokAndWritesThePerson()
    {
        _people
            .Setup(p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Guid.NewGuid());
        _people
            .Setup(p => p.InviteImportedAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<MemberAccountInvitationModel>(ResultType.Success, new MemberAccountInvitationModel(Guid.NewGuid(), true)));

        var report = await _handler.Handle(
            new ImportRosterCommand(
                KurinKey,
                [Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Соколи", "2", "ivan@example.com")],
                FullMapping,
                CreateMissingGroups: true,
                DryRun: false),
            CancellationToken.None);

        report.Data!.CreatedCount.Should().Be(1);
        _groups.Verify(r => r.Create(It.IsAny<Group>(), It.IsAny<CancellationToken>()), Times.Once);
        _people.Verify(
            p => p.CreateImportedAsync(It.IsAny<ImportedMemberModel>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task AnEmptyRowInTheMiddleOfTheList_IsNotAnError()
    {
        var report = await RunAsync(
        [
            Row(2, "Петренко", "Іван", "01.01.2010", "скоб", "22.04.2024", "Ведмеді", "2", "ivan@example.com"),
            Row(4, "Коваль", "Марія", "02.02.2011", "учасник", "01.05.2023", "Ведмеді", "2", "maria@example.com")
        ]);

        report.Data!.CreatedCount.Should().Be(2);
        report.Data.Rows.Select(row => row.RowNumber).Should().Equal(2, 4);
    }
}
