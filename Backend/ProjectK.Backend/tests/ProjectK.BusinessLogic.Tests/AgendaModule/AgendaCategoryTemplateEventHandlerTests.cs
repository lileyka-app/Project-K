using ProjectK.BusinessLogic.Modules.AgendaModule.EventHandlers;
using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Entities.AgendaModule;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Tests.AgendaModule;

public class AgendaCategoryTemplateEventHandlerTests
{
    private static readonly Guid Kurin = Guid.NewGuid();

    private readonly Mock<IUnitOfWork> _uow = new();
    private readonly Mock<IAgendaCategoryRepository> _categories = new();
    private readonly List<AgendaCategory> _created = [];
    private readonly AgendaCategoryTemplateEventHandler _handler;

    public AgendaCategoryTemplateEventHandlerTests()
    {
        _uow.Setup(u => u.AgendaCategories).Returns(_categories.Object);
        _categories.Setup(r => r.Create(It.IsAny<AgendaCategory>(), It.IsAny<CancellationToken>()))
            .Callback<AgendaCategory, CancellationToken>((category, _) => _created.Add(category));
        _handler = new AgendaCategoryTemplateEventHandler(_uow.Object);
    }

    private void Existing(params AgendaCategory[] categories)
        => _categories.Setup(r => r.GetForKurinAsync(Kurin, true, It.IsAny<CancellationToken>())).ReturnsAsync(categories);

    [Fact]
    public async Task ANewKurin_StartsWithСходиниЗаходиТабори()
    {
        Existing();

        await _handler.Handle(new DomainEventNotification<KurinCreated>(new KurinCreated(Kurin)), default);

        _created.Select(category => category.Name).Should().Equal("Сходини", "Заходи", "Табори");
        _created.Should().OnlyContain(category => category.KurinKey == Kurin);
        _created.Single(category => category.Name == "Сходини").IsKurinSchedule.Should().BeTrue();
    }

    [Fact]
    public async Task AKurinWithAGroupAlready_KeepsItsOwn()
    {
        Existing(new AgendaCategory { KurinKey = Kurin, Name = "Наші сходини", ColorHex = "#2F855A" });

        await _handler.Handle(new DomainEventNotification<KurinCreated>(new KurinCreated(Kurin)), default);

        _created.Should().BeEmpty();
    }
}
