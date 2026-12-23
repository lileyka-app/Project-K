using ProjectK.BusinessLogic.Shared.Models;
using ProjectK.Common.Events.KurinModule;
using ProjectK.Common.Rules.AgendaModule;

namespace ProjectK.BusinessLogic.Modules.AgendaModule.EventHandlers;

/// <summary>
/// Gives a new kurin the template event groups (<see cref="AgendaCategoryTemplateRules"/>) on the unit of
/// work that creates it, so they commit with the kurin or not at all. A kurin that somehow already has a
/// group keeps its own.
/// </summary>
internal sealed class AgendaCategoryTemplateEventHandler(IUnitOfWork unitOfWork)
    : INotificationHandler<DomainEventNotification<KurinCreated>>
{
    public async Task Handle(DomainEventNotification<KurinCreated> notification, CancellationToken cancellationToken)
    {
        var kurinKey = notification.Event.KurinKey;
        if ((await unitOfWork.AgendaCategories.GetForKurinAsync(kurinKey, includeArchived: true, cancellationToken)).Count > 0)
        {
            return;
        }

        foreach (var category in AgendaCategoryTemplateRules.For(kurinKey))
        {
            unitOfWork.AgendaCategories.Create(category, cancellationToken);
        }
    }
}
