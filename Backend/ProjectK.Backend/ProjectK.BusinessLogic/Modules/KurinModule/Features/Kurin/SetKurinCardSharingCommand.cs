using System.Text.Json.Serialization;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>
/// Sets what the kurin lets its people under 18 share. Takes effect on the next scan of any card:
/// nothing is stored on the people themselves.
/// </summary>
public sealed record SetKurinCardSharingCommand(Guid KurinKey, bool MinorsMayShare, CardField MinorFields, bool MinorsMayLink)
    : IRequest<ServiceResult<KurinCardSharingDto>>;

internal sealed class SetKurinCardSharingCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser)
    : IRequestHandler<SetKurinCardSharingCommand, ServiceResult<KurinCardSharingDto>>
{
    public async Task<ServiceResult<KurinCardSharingDto>> Handle(SetKurinCardSharingCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return ServiceResult<KurinCardSharingDto>.Failure(ResultType.Forbidden, KurinErrors.CardSharingOtherKurin, "Card sharing is set from inside the kurin.");
        }

        var settings = await unitOfWork.KurinCardSharing.GetForKurinAsync(request.KurinKey, cancellationToken);
        if (settings is null)
        {
            settings = new KurinCardSharing { KurinKey = request.KurinKey };
            unitOfWork.KurinCardSharing.Create(settings);
        }

        settings.MinorsMayShare = request.MinorsMayShare;
        settings.MinorFields = request.MinorFields & CardField.All;
        settings.MinorsMayLink = request.MinorsMayShare && request.MinorsMayLink;
        settings.SetByUserKey = currentUser.UserId;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new ServiceResult<KurinCardSharingDto>(ResultType.Success, settings.ToDto());
    }
}
