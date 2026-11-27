using MediatR;
using ProjectK.BusinessLogic.Modules.KraiModule.Rules;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Krais;

/// <summary>Renames a край. Its code stays: kurins, profiles and the catalogue point at it.</summary>
public sealed record RenameKraiCommand(string Code, string Name) : IRequest<ServiceResult<KraiDto>>;

internal sealed class RenameKraiCommandHandler : IRequestHandler<RenameKraiCommand, ServiceResult<KraiDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBackendCacheService _cache;
    private readonly ICatalogKraiNameService _catalogNames;

    public RenameKraiCommandHandler(IUnitOfWork unitOfWork, IBackendCacheService cache, ICatalogKraiNameService catalogNames)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _catalogNames = catalogNames;
    }

    public async Task<ServiceResult<KraiDto>> Handle(RenameKraiCommand request, CancellationToken cancellationToken)
    {
        if (KraiNameRules.Clean(request.Name) is not { } name)
        {
            return KraiNameRules.Invalid();
        }

        var code = Krai.NormalizeCode(request.Code) ?? string.Empty;
        var krai = await _unitOfWork.Krais.GetForUpdateAsync(code, cancellationToken);
        if (krai is null)
        {
            return ServiceResult<KraiDto>.Failure(ResultType.NotFound, KraiErrors.KraiNotFound, "Krai not found.");
        }

        if (krai.Name != name && await KraiNameRules.TakenAsync(_unitOfWork, name, except: krai.Code, cancellationToken))
        {
            return KraiNameRules.Taken(name);
        }

        if (krai.Name != name)
        {
            krai.Name = name;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            _cache.Invalidate(BackendCacheRules.KraiProfileReads);
            _catalogNames.Name(krai.Code, name);
        }

        var kurins = await _unitOfWork.Kurins.GetAllAsync(cancellationToken);
        return new ServiceResult<KraiDto>(ResultType.Success, krai.ToDto(kurins.Count(k => k.KraiCode == krai.Code)));
    }
}
