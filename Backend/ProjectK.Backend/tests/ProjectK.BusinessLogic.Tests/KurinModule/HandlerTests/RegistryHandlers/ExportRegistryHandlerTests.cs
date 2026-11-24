using FluentAssertions;
using MediatR;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Registry;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Entities.KurinModule.Tags;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.RegistryHandlers;

/// <summary>
/// The реєстр as a file. Asserted on the tables handed to the writer rather than on the bytes:
/// what belongs in the реєстр is this handler's decision, and what an .xlsx looks like is not.
/// </summary>
public class ExportRegistryHandlerTests
{
    private readonly Mock<ISender> _sender = new();
    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IKurinRepository> _kurins = new();
    private readonly Mock<ISpreadsheetWriteService> _writer = new();
    private readonly Mock<IKurinTagRepository> _tags = new();
    private readonly ExportRegistryQueryHandler _handler;

    private readonly Guid _kurinKey = Guid.NewGuid();
    private IReadOnlyList<SheetTableModel> _written = [];

    public ExportRegistryHandlerTests()
    {
        _uow.Setup(u => u.Kurins).Returns(_kurins.Object);
        _uow.Setup(u => u.KurinTags).Returns(_tags.Object);
        _tags.Setup(t => t.GetForKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        KurinOfBranch(KurinBranch.UPYu);

        _writer
            .Setup(w => w.Write(It.IsAny<IReadOnlyList<SheetTableModel>>()))
            .Callback<IReadOnlyList<SheetTableModel>>(sheets => _written = sheets)
            .Returns([1, 2, 3]);

        _handler = new ExportRegistryQueryHandler(
            _sender.Object,
            _uow.Object,
            _writer.Object,
            TimeProvider.System);
    }

    private void KurinOfBranch(KurinBranch branch)
        => _kurins
            .Setup(k => k.GetByKeyAsync(_kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Kurin(3, branch) { KurinKey = _kurinKey });

    private static MemberDto Person(
        string lastName,
        PlastLevel? level,
        bool isStaff = false,
        string? groupName = null,
        params string[] mentored)
        => TestMemberDto.Blank with
        {
            MemberKey = Guid.NewGuid(),
            FirstName = "Тест",
            LastName = lastName,
            MiddleName = string.Empty,
            Email = "a@b.c",
            PhoneNumber = "0500000000",
            LatestPlastLevel = level,
            GroupName = groupName,
            IsStaff = isStaff,
            MentoredGroupNames = mentored,
            PlastLevelHistories = level is null
                ? []
                : [new PlastLevelHistoryDto { PlastLevel = level.Value, DateAchieved = new DateOnly(2024, 5, 1) }]
        };

    private void RosterIs(params MemberDto[] people)
        => _sender
            .Setup(s => s.Send(It.Is<GetMembersQuery>(q => q.KurinKey == _kurinKey && q.GroupKey == Guid.Empty), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ServiceResult<IEnumerable<MemberDto>>(ResultType.Success, people));

    private Task<ServiceResult<RegistryFileModel>> Export(params string[] columnIds)
        => _handler.Handle(new ExportRegistryQuery(_kurinKey, columnIds), CancellationToken.None);

    private Dictionary<string, int?> Tally()
        => _written
            .Single(sheet => sheet.Name == "Чисельність")
            .Rows
            .ToDictionary(row => row[0].Text!, row => row[1].Number);

    /// <summary>
    /// Tags go out by name, and only those the roster read already let the caller see: the export
    /// names whatever keys it is given and adds none of its own.
    /// </summary>
    [Fact]
    public async Task TagsColumn_ShouldNameThePersonsTags_InOrder()
    {
        var camp = new KurinTag { KurinKey = _kurinKey, Name = "Табір" };
        var novice = new KurinTag { KurinKey = _kurinKey, Name = "Новики" };
        _tags.Setup(t => t.GetForKurinAsync(_kurinKey, It.IsAny<CancellationToken>())).ReturnsAsync([camp, novice]);
        var tagged = Person("Юнак", PlastLevel.Uchasnyk);
        tagged.TagKeys = [camp.KurinTagKey, novice.KurinTagKey];
        RosterIs(tagged, Person("Без тегів", PlastLevel.Uchasnyk));

        await Export("tags");

        var youth = _written.Single(sheet => sheet.Name == "Юнаки");
        youth.Headers.Should().Equal("Прізвище та ім'я", "Теги");
        youth.Rows.Single(row => row[0].Text == "Юнак Тест")[1].Text.Should().Be("Новики, Табір");
        youth.Rows.Single(row => row[0].Text == "Без тегів Тест")[1].Text.Should().BeNull();
    }

    [Fact]
    public async Task ShouldWriteYouthAndStaffToTheirOwnSheets()
    {
        RosterIs(
            Person("Юнак", PlastLevel.Uchasnyk, groupName: "Alpha"),
            Person("Виховна", PlastLevel.Starshoplastun, isStaff: true, mentored: "Alpha"));

        await Export("groupName");

        var youth = _written.Single(sheet => sheet.Name == "Юнаки");
        var staff = _written.Single(sheet => sheet.Name == "Впорядники");

        youth.Rows.Should().ContainSingle();
        youth.Rows[0][0].Text.Should().Be("Юнак Тест");
        staff.Rows.Should().ContainSingle();
        staff.Rows[0][0].Text.Should().Be("Виховна Тест");
    }

    /// <summary>
    /// A виховник's own гурток is nearly always empty — they are placed in the kurin, not in a
    /// гурток — so that column is swapped for the one that answers the question actually being
    /// asked, and it is there whether or not the screen had it turned on.
    /// </summary>
    [Fact]
    public async Task StaffSheet_ShouldLeadWithTheGroupsTheyMentor_EvenWhenTheColumnWasNotChosen()
    {
        RosterIs(Person("Виховна", PlastLevel.Starshoplastun, true, null, "Alpha", "Beta"));

        await Export("groupName", "phoneNumber");

        var staff = _written.Single(sheet => sheet.Name == "Впорядники");

        staff.Headers.Should().Equal("Прізвище та ім'я", "Гурток (закріплення)", "Телефон");
        staff.Rows[0][1].Text.Should().Be("Alpha, Beta");
    }

    [Fact]
    public async Task Tally_ShouldCountYouthByLevel_AndLeaveStaffOut()
    {
        RosterIs(
            Person("Один", PlastLevel.Uchasnyk),
            Person("Два", PlastLevel.Uchasnyk),
            Person("Три", PlastLevel.Skob),
            Person("Виховна", PlastLevel.Uchasnyk, isStaff: true));

        await Export();

        var counts = Tally();

        counts["пл. уч."].Should().Be(2, "the виховник is кадра, not юнацтво");
        counts["пл. скоб / вірл."].Should().Be(1);
        counts["Разом"].Should().Be(3);
    }

    /// <summary>
    /// Someone with no ступінь recorded still has to appear somewhere, or the column stops adding
    /// up to the roster — and a missing ступінь is the very thing this table is read to find.
    /// </summary>
    [Fact]
    public async Task Tally_ShouldNotSwallowPeopleWithNoLevel()
    {
        RosterIs(Person("Безступеневий", level: null), Person("Учасник", PlastLevel.Uchasnyk));

        await Export();

        var counts = Tally();

        counts["Без ступеня / інший"].Should().Be(1);
        counts["Разом"].Should().Be(2);
    }

    /// <summary>
    /// A УПЮ kurin has no use for сеньйорські rows and a УПС kurin does. The tally follows the
    /// same ladder the columns do rather than a list of its own.
    /// </summary>
    [Fact]
    public async Task Tally_ShouldFollowTheKurinsBranch()
    {
        KurinOfBranch(KurinBranch.UPS);
        RosterIs(Person("Сеньйор", PlastLevel.SeniorPratsi));

        await Export();

        var counts = Tally();

        counts.Should().ContainKey("пл. сен. праці");
        counts["пл. сен. праці"].Should().Be(1);
        counts.Should().NotContainKey("Без ступеня / інший");
        counts.Should().NotContainKey("пл. уч.");
        counts.Should().NotContainKey("ст. пл.");
    }

    /// <summary>A senior kurin has no гуртки and no кадра: its people go on one sheet of члени.</summary>
    [Fact]
    public async Task ShouldWriteOneSheetOfMembers_ForASeniorKurin()
    {
        KurinOfBranch(KurinBranch.USP);
        RosterIs(Person("Скоб", PlastLevel.Starshoplastun));

        await Export();

        _written.Select(sheet => sheet.Name).Should().Equal("Члени", "Чисельність");
        _written[0].Rows.Should().ContainSingle();
    }
}
