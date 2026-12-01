using ProjectK.BusinessLogic.Modules.KraiModule.Rules;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Krais;

/// <summary>Renames a край. Its code stays: kurins, profiles and the catalogue point at it.</summary>
public sealed record RenameKraiCommand(string Code, string Name) : IRequest<ServiceResult<KraiDto>>;

internal sealed class RenameKraiCommandHandler(
    IUnitOfWork unitOfWork,
    IBackendCacheService cache,
    ICatalogKraiNameService catalogNames)
    : IRequestHandler<RenameKraiCommand, ServiceResult<KraiDto>>
{
    public async Task<ServiceResult<KraiDto>> Handle(RenameKraiCommand request, CancellationToken cancellationToken)
    {
        if (KraiNameRules.Clean(request.Name) is not { } name)
        {
            return KraiNameRules.Invalid();
        }

        var code = Krai.NormalizeCode(request.Code) ?? string.Empty;
        var krai = await unitOfWork.Krais.GetForUpdateAsync(code, cancellationToken);
        if (krai is null)
        {
            return ServiceResult<KraiDto>.Failure(ResultType.NotFound, KraiErrors.KraiNotFound, "Krai not found.");
        }

        if (krai.Name != name && await KraiNameRules.TakenAsync(unitOfWork, name, except: krai.Code, cancellationToken))
        {
            return KraiNameRules.Taken(name);
        }

        if (krai.Name != name)
        {
            krai.Name = name;
            await unitOfWork.SaveChangesAsync(cancellationToken);
            cache.Invalidate(BackendCacheRules.KraiProfileReads);
            catalogNames.Name(krai.Code, name);
        }

        var kurins = await unitOfWork.Kurins.GetAllAsync(cancellationToken);
        return new ServiceResult<KraiDto>(ResultType.Success, krai.ToDto(kurins.Count(k => k.KraiCode == krai.Code)));
    }
}
