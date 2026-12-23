using Microsoft.Extensions.Options;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;
using ProjectK.BusinessLogic.Modules.KurinModule.Models;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.JournalModule;
using ProjectK.Common.Enums.JournalModule;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Options.KraiModule;
using ProjectK.Common.Options.KurinModule;
using ProjectK.Common.Rules.JournalModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.KurinHandlers;

public class UpsertKurinHandlerTests
{
    private readonly IBlobReadLinkService _links;
    private readonly Mock<IKurinRepository> _kurinRepositoryMock;
    private readonly Mock<IKraiRepository> _kraiRepositoryMock;
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IBackendCacheService> _cacheMock;
    private readonly UpsertKurinCommandHandler _handler;
    private readonly JournalRecorder _journal = new(Mock.Of<ICurrentUserContext>());

    public UpsertKurinHandlerTests()
    {
        _links = FakeBlobReadLinks.Instance;

        _kurinRepositoryMock = new Mock<IKurinRepository>();
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _cacheMock = new Mock<IBackendCacheService>();

        _kraiRepositoryMock = new Mock<IKraiRepository>();
        _kraiRepositoryMock.Setup(r => r.ExistsAsync(It.IsIn("ua", "cz"), It.IsAny<CancellationToken>())).ReturnsAsync(true);

        _unitOfWorkMock.Setup(uow => uow.Kurins).Returns(_kurinRepositoryMock.Object);
        _unitOfWorkMock.Setup(uow => uow.Krais).Returns(_kraiRepositoryMock.Object);

        _handler = new UpsertKurinCommandHandler(_unitOfWorkMock.Object, _links, _cacheMock.Object, Options.Create(new KurinNumberOptions()), Options.Create(new KraiOptions()), _journal.Audit, Mock.Of<IMembershipService>(), Mock.Of<IDomainEventPublisher>());
    }

    [Fact]
    public async Task Handle_WhenCreatingNewKurin_ShouldCreateAndReturnSuccess()
    {
        // Arrange
        var number = 123;
        var command = new UpsertKurinCommand(number);
        Kurin savedKurin = null!;

        _kurinRepositoryMock.Setup(r => r.Create(It.IsAny<Kurin>(), default))
            .Callback<Kurin, CancellationToken>((k, _) =>
            {
                k.KurinKey.Should().NotBeEmpty();
                k.Number.Should().Be(number);
                savedKurin = k;
            });

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.Type.Should().Be(ResultType.Created);
        result.Data.Should().NotBeNull();
        result.Data.Number.Should().Be(number);
        result.Data.KurinKey.Should().Be(savedKurin.KurinKey);

        _kurinRepositoryMock.Verify(r => r.Create(It.IsAny<Kurin>(), default), Times.Once);
        _kurinRepositoryMock.Verify(r => r.Update(It.IsAny<Kurin>(), default), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
        _cacheMock.Verify(c => c.Invalidate(BackendCacheRules.KurinReads), Times.Once);
        _cacheMock.Verify(c => c.Invalidate(BackendCacheRules.GroupReads), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUpdatingExistingKurin_ShouldUpdateAndReturnSuccess()
    {
        // Arrange
        var kurinKey = Guid.NewGuid();
        var oldNumber = 123;
        var newNumber = 156;
        var existingKurin = new Kurin(oldNumber) { KurinKey = kurinKey };
        var command = new UpsertKurinCommand(kurinKey, newNumber, "  Kyiv  ", "  Ukraine  ", "  Some Patron  ", "  Long form notes  ", profileVerificationEnabled: true);

        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default))
            .ReturnsAsync(existingKurin);

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.Type.Should().Be(ResultType.Success);
        result.Data.Should().NotBeNull();
        result.Data.Number.Should().Be(newNumber);
        result.Data.KurinKey.Should().Be(kurinKey);

        existingKurin.Number.Should().Be(newNumber);
        existingKurin.Stanytsia.Should().Be("Kyiv");
        existingKurin.RegionOrCountry.Should().Be("Ukraine");
        existingKurin.NamedAfter.Should().Be("Some Patron");
        existingKurin.Description.Should().Be("Long form notes");
        existingKurin.ProfileVerificationEnabled.Should().BeTrue();
        result.Data.ProfileVerificationEnabled.Should().BeTrue();

        _kurinRepositoryMock.Verify(r => r.Update(existingKurin, default), Times.Once);
        _kurinRepositoryMock.Verify(r => r.Create(It.IsAny<Kurin>(), default), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUpdating_ShouldWriteOnlyTheKurinsOwnRecord()
    {
        var kurinKey = Guid.NewGuid();
        var created = new DateTime(2025, 1, 2, 3, 4, 5, DateTimeKind.Utc);
        var kurin = new Kurin(12)
        {
            KurinKey = kurinKey,
            KraiCode = "cz",
            EmblemBlobName = "kurin-emblems/old.png",
            RoleNames = "{\"Pysar\":\"Скриптор\"}",
            AccessPolicy = "{\"policy\":1}",
            HiddenCardFields = "school",
            TaskAutoArchiveAfterDays = 7,
            TaskArchivePurgeAfterDays = 70,
            ScoreEnabled = false,
            CreatedDate = created,
            UpdatedDate = created
        };
        var command = new UpsertKurinCommand(Guid.NewGuid(), 13, " Brno ", " CZ ", " Patron ", " Notes ", profileVerificationEnabled: true)
        {
            KraiCode = "ua",
            ScoreEnabled = true
        };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(command.KurinKey, default)).ReturnsAsync(kurin);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(command, default);

        result.Type.Should().Be(ResultType.Success);
        kurin.Should().BeEquivalentTo(new
        {
            Number = (int?)13,
            Stanytsia = "Brno",
            RegionOrCountry = "CZ",
            NamedAfter = "Patron",
            Description = "Notes",
            ProfileVerificationEnabled = true,
            ScoreEnabled = (bool?)true,
            KurinKey = kurinKey,
            KraiCode = "cz",
            Branch = Ulad.UPYu,
            EmblemBlobName = "kurin-emblems/old.png",
            RoleNames = "{\"Pysar\":\"Скриптор\"}",
            AccessPolicy = "{\"policy\":1}",
            HiddenCardFields = "school",
            TaskAutoArchiveAfterDays = (int?)7,
            TaskArchivePurgeAfterDays = (int?)70,
            CreatedDate = created
        });
        kurin.UpdatedDate.Should().BeAfter(created);
    }

    [Theory]
    [InlineData(121, null, null, "StanytsiaTooLong")]
    [InlineData(null, 121, null, "RegionOrCountryTooLong")]
    [InlineData(null, null, 201, "NamedAfterTooLong")]
    [InlineData(null, null, 4001, "DescriptionTooLong")]
    public async Task Handle_WhenProfileFieldsAreTooLong_ShouldReturnBadRequest(
        int? stanytsiaLength,
        int? regionLength,
        int? namedAfterOrDescriptionLength,
        string expectedErrorCode)
    {
        // Arrange
        var command = new UpsertKurinCommand(
            Guid.NewGuid(),
            123,
            stanytsiaLength.HasValue ? new string('a', stanytsiaLength.Value) : null,
            regionLength.HasValue ? new string('a', regionLength.Value) : null,
            expectedErrorCode == "NamedAfterTooLong" ? new string('a', namedAfterOrDescriptionLength!.Value) : null,
            expectedErrorCode == "DescriptionTooLong" ? new string('a', namedAfterOrDescriptionLength!.Value) : null);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be(expectedErrorCode);
        _kurinRepositoryMock.Verify(r => r.GetByKeyAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenSaveChangesFails_ShouldReturnInternalServerError()
    {
        // Arrange
        var number = 123;
        var command = new UpsertKurinCommand(number);

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(0);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.Type.Should().Be(ResultType.InternalServerError);
        result.Data.Should().BeNull();

        _kurinRepositoryMock.Verify(r => r.Create(It.IsAny<Kurin>(), default), Times.Once);
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(default), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenRepositoryThrowsException_ShouldPropagateException()
    {
        // Arrange
        var kurinKey = Guid.NewGuid();
        var number = 123;
        var command = new UpsertKurinCommand(kurinKey, number);
        var expectedException = new Exception("Database error");

        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default))
            .ThrowsAsync(expectedException);

        // Act & Assert
        var exception = await Assert.ThrowsAsync<Exception>(() => _handler.Handle(command, default));
        exception.Should().BeSameAs(expectedException);
    }

    [Fact]
    public async Task Handle_WhenMappingWorks_ShouldMapCorrectly()
    {
        // Arrange
        var number = 123;
        var command = new UpsertKurinCommand(number);
        Kurin savedKurin = null!;

        _kurinRepositoryMock.Setup(r => r.Create(It.IsAny<Kurin>(), default))
            .Callback<Kurin, CancellationToken>((k, _) => savedKurin = k);

        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        // Act
        var result = await _handler.Handle(command, default);

        // Assert
        result.Data.Should().BeEquivalentTo(new { savedKurin.KurinKey, Number = number, savedKurin.KraiCode, savedKurin.Branch, ScoreEnabled = true, CanRenameRoles = false, EmblemUrl = (string?)null });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    [InlineData(201)]
    [InlineData(1153)]
    public async Task Handle_WhenNewNumberIsOutsideTheRange_ShouldReturnBadRequest(int number)
    {
        var result = await _handler.Handle(new UpsertKurinCommand(number), default);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("KurinNumberOutOfRange");
        _kurinRepositoryMock.Verify(r => r.Create(It.IsAny<Kurin>(), default), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenTheRangeIsRaised_ShouldAcceptTheHigherNumber()
    {
        var handler = new UpsertKurinCommandHandler(
            _unitOfWorkMock.Object, _links, _cacheMock.Object, Options.Create(new KurinNumberOptions { MaxNumber = 350 }), Options.Create(new KraiOptions()), _journal.Audit, Mock.Of<IMembershipService>(), Mock.Of<IDomainEventPublisher>());
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await handler.Handle(new UpsertKurinCommand(300), default);

        result.Type.Should().Be(ResultType.Created);
        result.Data!.Number.Should().Be(300);
    }

    [Fact]
    public async Task Handle_WhenAKurinKeepsANumberOutsideTheRange_ShouldStillUpdate()
    {
        var kurinKey = Guid.NewGuid();
        var testKurin = new Kurin(0) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(testKurin);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(new UpsertKurinCommand(kurinKey, 0, "Lviv"), default);

        result.Type.Should().Be(ResultType.Success);
        testKurin.Number.Should().Be(0);
        testKurin.Stanytsia.Should().Be("Lviv");

        var entry = _journal.Entries.Should().ContainSingle().Subject;
        entry.Area.Should().Be(JournalArea.Settings);
        entry.Action.Should().Be(JournalActionRules.Settings.KurinChanged);
        entry.KurinKey.Should().Be(kurinKey);
        entry.Changes.Should().Equal(new JournalChangeDto("stanytsia", null, "Lviv"));
    }

    [Fact]
    public async Task Handle_WhenTheVerificationFlagAndNumberChange_RecordsBoth_AndNothingWhenResent()
    {
        var kurinKey = Guid.NewGuid();
        var kurin = new Kurin(47) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(kurin);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        await _handler.Handle(new UpsertKurinCommand(kurinKey, 48, profileVerificationEnabled: true), default);
        await _handler.Handle(new UpsertKurinCommand(kurinKey, 48, profileVerificationEnabled: true), default);

        _journal.Entries.Should().ContainSingle().Which.Changes.Should().Equal(
            new JournalChangeDto("number", "47", "48"),
            new JournalChangeDto("profileVerificationEnabled", "false", "true"));
    }

    [Fact]
    public async Task Handle_ShouldRenameASeniorKurinsRoles_ButKeepTheUsualNamesInUpyu()
    {
        var senior = new Kurin(5, Ulad.USP);
        var youth = new Kurin(47);
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(senior.KurinKey, default)).ReturnsAsync(senior);
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(youth.KurinKey, default)).ReturnsAsync(youth);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        var names = new Dictionary<string, string?> { ["Pysar"] = "  Скриптор ", ["Skarbnyk"] = "" };

        var renamed = await _handler.Handle(new UpsertKurinCommand(senior.KurinKey, 5) { RoleNames = names }, default);
        var refused = await _handler.Handle(new UpsertKurinCommand(youth.KurinKey, 47) { RoleNames = names }, default);
        var unknown = await _handler.Handle(new UpsertKurinCommand(senior.KurinKey, 5) { RoleNames = new Dictionary<string, string?> { ["Hurtkoviy"] = "Ватажок" } }, default);

        renamed.Data!.RoleNames.Should().Equal(new Dictionary<string, string> { ["Pysar"] = "Скриптор" });
        refused.ErrorCode.Should().Be(KurinRoleRules.NotAvailableCode);
        unknown.ErrorCode.Should().Be(KurinRoleRules.InvalidCode);
        youth.RoleNames.Should().BeNull();

        var wholeRecord = await _handler.Handle(new UpsertKurinCommand(youth.KurinKey, 47, "Lviv") { RoleNames = new Dictionary<string, string?>() }, default);
        wholeRecord.Type.Should().Be(ResultType.Success, "an empty map from a client that sends the whole record is no change");
    }

    [Fact]
    public async Task Handle_ShouldSwitchScoreOff_AndLeaveItAlone_WhenNotAsked()
    {
        var kurinKey = Guid.NewGuid();
        var kurin = new Kurin(47) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(kurin);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var off = await _handler.Handle(new UpsertKurinCommand(kurinKey, 47) { ScoreEnabled = false }, default);
        off.Data!.ScoreEnabled.Should().BeFalse();

        var untouched = await _handler.Handle(new UpsertKurinCommand(kurinKey, 47, "Lviv"), default);
        untouched.Data!.ScoreEnabled.Should().BeFalse();
        kurin.ScoreEnabled.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenPreparatoryKurinTakesAFreeNumber_ShouldStopBeingPreparatory()
    {
        var kurinKey = Guid.NewGuid();
        var preparatory = new Kurin(null) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(preparatory);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(new UpsertKurinCommand(kurinKey, 47), default);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.IsPreparatory.Should().BeFalse();
        preparatory.Number.Should().Be(47);
    }

    [Fact]
    public async Task Handle_WhenPreparatoryKurinTakesATakenNumber_ShouldReturnConflict()
    {
        var kurinKey = Guid.NewGuid();
        var preparatory = new Kurin(null) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(preparatory);
        _kurinRepositoryMock.Setup(r => r.GetByNumberAsync("ua", 47, default)).ReturnsAsync(new Kurin(47));

        var result = await _handler.Handle(new UpsertKurinCommand(kurinKey, 47), default);

        result.Type.Should().Be(ResultType.Conflict);
        result.ErrorCode.Should().Be("KurinNumberTaken");
        preparatory.Number.Should().BeNull();
        _unitOfWorkMock.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNumberIsCleared_ShouldMakeTheKurinPreparatory()
    {
        var kurinKey = Guid.NewGuid();
        var kurin = new Kurin(47) { KurinKey = kurinKey };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(kurin);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(new UpsertKurinCommand(kurinKey, null), default);

        result.Type.Should().Be(ResultType.Success);
        result.Data!.IsPreparatory.Should().BeTrue();
        kurin.Number.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WhenCreatingWithoutAKrai_ShouldUseTheDefault()
    {
        Kurin savedKurin = null!;
        _kurinRepositoryMock.Setup(r => r.Create(It.IsAny<Kurin>(), default))
            .Callback<Kurin, CancellationToken>((k, _) => savedKurin = k);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        var handler = new UpsertKurinCommandHandler(
            _unitOfWorkMock.Object, _links, _cacheMock.Object, Options.Create(new KurinNumberOptions()), Options.Create(new KraiOptions { Default = "cz" }), _journal.Audit, Mock.Of<IMembershipService>(), Mock.Of<IDomainEventPublisher>());

        var result = await handler.Handle(new UpsertKurinCommand(12), default);

        result.Type.Should().Be(ResultType.Created);
        savedKurin.KraiCode.Should().Be("cz");
        result.Data!.KraiCode.Should().Be("cz");
    }

    [Fact]
    public async Task Handle_WhenCreating_ShouldAnnounceTheNewKurin()
    {
        Kurin savedKurin = null!;
        _kurinRepositoryMock.Setup(r => r.Create(It.IsAny<Kurin>(), default))
            .Callback<Kurin, CancellationToken>((k, _) => savedKurin = k);
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);
        var events = new Mock<IDomainEventPublisher>();
        var handler = new UpsertKurinCommandHandler(
            _unitOfWorkMock.Object, _links, _cacheMock.Object, Options.Create(new KurinNumberOptions()), Options.Create(new KraiOptions()), _journal.Audit, Mock.Of<IMembershipService>(), events.Object);

        await handler.Handle(new UpsertKurinCommand(12), default);

        events.Verify(e => e.PublishAsync(It.Is<KurinCreated>(created => created.KurinKey == savedKurin.KurinKey), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTheNumberIsTakenInAnotherKrai_ShouldStillCreate()
    {
        _kurinRepositoryMock.Setup(r => r.GetByNumberAsync("ua", 12, default)).ReturnsAsync(new Kurin(12));
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(new UpsertKurinCommand(12, "cz"), default);

        result.Type.Should().Be(ResultType.Created);
        result.Data!.KraiCode.Should().Be("cz");
        _kurinRepositoryMock.Verify(r => r.GetByNumberAsync("cz", 12, default), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenTheKraiIsUnknown_ShouldReturnBadRequest()
    {
        var result = await _handler.Handle(new UpsertKurinCommand(12, "xx"), default);

        result.Type.Should().Be(ResultType.BadRequest);
        result.ErrorCode.Should().Be("UnknownKrai");
        _kurinRepositoryMock.Verify(r => r.Create(It.IsAny<Kurin>(), default), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUpdating_ShouldCheckTheNumberWithinTheKurinsOwnKrai()
    {
        var kurinKey = Guid.NewGuid();
        var kurin = new Kurin(5) { KurinKey = kurinKey, KraiCode = "cz" };
        _kurinRepositoryMock.Setup(r => r.GetByKeyAsync(kurinKey, default)).ReturnsAsync(kurin);
        _kurinRepositoryMock.Setup(r => r.GetByNumberAsync("ua", 47, default)).ReturnsAsync(new Kurin(47));
        _unitOfWorkMock.Setup(u => u.SaveChangesAsync(default)).ReturnsAsync(1);

        var result = await _handler.Handle(new UpsertKurinCommand(kurinKey, 47), default);

        result.Type.Should().Be(ResultType.Success);
        kurin.Number.Should().Be(47);
        kurin.KraiCode.Should().Be("cz");
    }
}
