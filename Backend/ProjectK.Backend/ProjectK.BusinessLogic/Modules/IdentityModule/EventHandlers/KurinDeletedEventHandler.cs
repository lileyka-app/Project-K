using MediatR;
using ProjectK.BusinessLogic.Services.Events;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Events.KurinModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.EventHandlers;

/// <summary>
/// Forgets the deleted kurin on every account that stood in it. An account remembers its kurin by a
/// bare key, and nothing in the schema clears it; left alone, everyone who had stepped into the kurin
/// would keep signing in to a key that no longer exists — shown a kurin, offered no way out of it
/// (STAB-05). The change stays on the request's unit of work and commits with the deletion.
/// </summary>
internal sealed class KurinDeletedEventHandler : INotificationHandler<DomainEventNotification<KurinDeleted>>
{
    private readonly IUnitOfWork _unitOfWork;

    public KurinDeletedEventHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public Task Handle(DomainEventNotification<KurinDeleted> notification, CancellationToken cancellationToken) =>
        _unitOfWork.Users.DetachFromKurinAsync(notification.Event.KurinKey, cancellationToken);
}
