using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.KurinModule;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;

/// <summary>Moves a kurin to another край. Admin-only: the край decides what the kurin sees.</summary>
public sealed record SetKurinKraiCommand(Guid KurinKey, string KraiCode) : IRequest<ServiceResult<KurinDto>>;

internal sealed class SetKurinKraiCommandHandler(
    IUnitOfWork unitOfWork,
    IBlobReadLinkService links,
    IBackendCacheService cache,
    IMembershipService memberships)
    : IRequestHandler<SetKurinKraiCommand, ServiceResult<KurinDto>>
{
    public async Task<ServiceResult<KurinDto>> Handle(SetKurinKraiCommand request, CancellationToken cancellationToken)
    {
        var kraiCode = request.KraiCode?.Trim().ToLowerInvariant() ?? string.Empty;

        var kurin = await unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return KurinErrors.NotFound<KurinDto>();
        }

        if (kurin.KraiCode == kraiCode)
        {
            return new ServiceResult<KurinDto>(ResultType.Success, kurin.ToDto(links, await memberships.CountCurrentInKurinAsync(kurin.KurinKey, cancellationToken)));
        }

        if (!await unitOfWork.Krais.ExistsAsync(kraiCode, cancellationToken))
        {
            return ServiceResult<KurinDto>.Failure(ResultType.BadRequest, KurinErrors.UnknownKrai, $"There is no край '{kraiCode}'.");
        }

        // The numbers travel with the kurin, so each has to be free in its гілка of the край it moves to.
        foreach (var numbering in kurin.Numbering)
        {
            if (numbering.Number is int number
                && await unitOfWork.Kurins.IsNumberTakenAsync(kraiCode, numbering.Branch, number, kurin.KurinKey, cancellationToken))
            {
                return ServiceResult<KurinDto>.Failure(ResultType.Conflict, KurinErrors.KurinNumberTaken, "A kurin with this number already exists in that край.");
            }
        }

        kurin.KraiCode = kraiCode;
        unitOfWork.Kurins.Update(kurin, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        cache.Invalidate(BackendCacheRules.KurinReads);
        cache.Invalidate(BackendCacheRules.GroupReads);

        return new ServiceResult<KurinDto>(ResultType.Success, kurin.ToDto(links, await memberships.CountCurrentInKurinAsync(kurin.KurinKey, cancellationToken)));
    }
}
