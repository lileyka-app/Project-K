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
public sealed record GetKraiOptionsQuery : IRequest<ServiceResult<IReadOnlyList<KraiNameDto>>>;

internal sealed class GetKraiOptionsQueryHandler : IRequestHandler<GetKraiOptionsQuery, ServiceResult<IReadOnlyList<KraiNameDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly KraiOptions _krai;

    public GetKraiOptionsQueryHandler(IUnitOfWork unitOfWork, IOptions<KraiOptions> krai)
    {
        _unitOfWork = unitOfWork;
        _krai = krai.Value;
    }

    public async Task<ServiceResult<IReadOnlyList<KraiNameDto>>> Handle(GetKraiOptionsQuery request, CancellationToken cancellationToken)
    {
        var krais = await _unitOfWork.Krais.GetAllAsync(cancellationToken);

        IReadOnlyList<KraiNameDto> response = krais
            .Select(krai => krai.ToNameDto(_krai.Default))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiNameDto>>(ResultType.Success, response);
    }
}
