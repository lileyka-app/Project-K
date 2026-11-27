using MediatR;
using Microsoft.Extensions.Options;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Options.KurinModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;

/// <summary>The numbers a kurin may carry, so the forms can say so before the server refuses.</summary>
public sealed record GetKurinNumberRangeQuery : IRequest<ServiceResult<KurinNumberRangeDto>>;

internal sealed class GetKurinNumberRangeQueryHandler : IRequestHandler<GetKurinNumberRangeQuery, ServiceResult<KurinNumberRangeDto>>
{
    private readonly KurinNumberOptions _numbers;

    public GetKurinNumberRangeQueryHandler(IOptions<KurinNumberOptions> numbers)
    {
        _numbers = numbers.Value;
    }

    public Task<ServiceResult<KurinNumberRangeDto>> Handle(GetKurinNumberRangeQuery request, CancellationToken cancellationToken)
    {
        var range = new KurinNumberRangeDto(KurinNumberOptions.MinNumber, _numbers.MaxNumber);
        return Task.FromResult(new ServiceResult<KurinNumberRangeDto>(ResultType.Success, range));
    }
}
