using MediatR;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.KraiModule;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Krais;

/// <summary>
/// Only the codes and names of the краї, for the public waitlist form to offer: nothing about the
/// kurins in them, since anyone may read it.
/// </summary>
public sealed record GetKraiNamesQuery : IRequest<ServiceResult<IReadOnlyList<KraiNameDto>>>;

internal sealed class GetKraiNamesQueryHandler : IRequestHandler<GetKraiNamesQuery, ServiceResult<IReadOnlyList<KraiNameDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly KraiOptions _krai;

    public GetKraiNamesQueryHandler(IUnitOfWork unitOfWork, IOptions<KraiOptions> krai)
    {
        _unitOfWork = unitOfWork;
        _krai = krai.Value;
    }

    public async Task<ServiceResult<IReadOnlyList<KraiNameDto>>> Handle(GetKraiNamesQuery request, CancellationToken cancellationToken)
    {
        var krais = await _unitOfWork.Krais.GetAllAsync(cancellationToken);

        IReadOnlyList<KraiNameDto> response = krais
            .Select(krai => krai.ToNameDto(_krai.Default))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiNameDto>>(ResultType.Success, response);
    }
}

/// <summary>The краї this instance knows, with how many kurins each holds.</summary>
public sealed record GetKraisQuery : IRequest<ServiceResult<IReadOnlyList<KraiDto>>>;

internal sealed class GetKraisQueryHandler : IRequestHandler<GetKraisQuery, ServiceResult<IReadOnlyList<KraiDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetKraisQueryHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<IReadOnlyList<KraiDto>>> Handle(GetKraisQuery request, CancellationToken cancellationToken)
    {
        var krais = await _unitOfWork.Krais.GetAllAsync(cancellationToken);
        var kurins = await _unitOfWork.Kurins.GetAllAsync(cancellationToken);
        var counts = kurins.GroupBy(k => k.KraiCode).ToDictionary(g => g.Key, g => g.Count());

        IReadOnlyList<KraiDto> response = krais
            .Select(krai => krai.ToDto(counts.GetValueOrDefault(krai.Code)))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiDto>>(ResultType.Success, response);
    }
}
