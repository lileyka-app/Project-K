using ProjectK.BusinessLogic.Modules.IdentityModule.EventHandlers;
using ProjectK.BusinessLogic.Modules.KurinModule.EventHandlers;
using ProjectK.BusinessLogic.Services.Events;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// Delivers the kurin's structural events to the handlers of the kurin and identity modules on the same unit of work, as
/// the in-process publisher does, so a kurin handler's test sees what its deletion clears.
/// </summary>
public sealed class KurinCleanupEvents : IDomainEventPublisher
{
    private readonly MembershipCleanupEventHandler _handler;
    private readonly KurinDeletedEventHandler _accounts;

    public KurinCleanupEvents(IUnitOfWork unitOfWork)
    {
        _handler = new MembershipCleanupEventHandler(unitOfWork, this);
        _accounts = new KurinDeletedEventHandler(unitOfWork);
    }

    public List<IDomainEvent> Published { get; } = [];

    public Task PublishAsync<TEvent>(TEvent domainEvent, CancellationToken cancellationToken = default)
        where TEvent : IDomainEvent
    {
        Published.Add(domainEvent);
        return domainEvent switch
        {
            KurinDeleted deleted => DeleteAsync(new DomainEventNotification<KurinDeleted>(deleted), cancellationToken),
            GroupDissolved dissolved => _handler.Handle(new DomainEventNotification<GroupDissolved>(dissolved), cancellationToken),
            _ => Task.CompletedTask,
        };
    }

    private async Task DeleteAsync(DomainEventNotification<KurinDeleted> notification, CancellationToken cancellationToken)
    {
        await _handler.Handle(notification, cancellationToken);
        await _accounts.Handle(notification, cancellationToken);
    }
}
