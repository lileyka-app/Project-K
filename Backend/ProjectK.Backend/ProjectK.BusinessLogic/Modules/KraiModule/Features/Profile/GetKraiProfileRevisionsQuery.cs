using MediatR;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Features.Profile;

/// <summary>Every saved revision of the край's profile, newest first.</summary>
public sealed record GetKraiProfileRevisionsQuery(string KraiCode) : IRequest<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>;

internal sealed class GetKraiProfileRevisionsQueryHandler : IRequestHandler<GetKraiProfileRevisionsQuery, ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIdentityModule _identity;

    public GetKraiProfileRevisionsQueryHandler(IUnitOfWork unitOfWork, IIdentityModule identity)
    {
        _unitOfWork = unitOfWork;
        _identity = identity;
    }

    public async Task<ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>> Handle(GetKraiProfileRevisionsQuery request, CancellationToken cancellationToken)
    {
        var code = Krai.NormalizeCode(request.KraiCode) ?? string.Empty;
        if (!await _unitOfWork.Krais.ExistsAsync(code, cancellationToken))
        {
            return KraiErrors.NotFound<IReadOnlyList<KraiProfileRevisionDto>>();
        }

        var revisions = await _unitOfWork.Krais.GetProfileRevisionsAsync(code, cancellationToken);
        var names = await _identity.GetAccountNamesAsync(revisions.Select(r => r.CreatedByUserKey).OfType<Guid>().ToHashSet(), cancellationToken);

        IReadOnlyList<KraiProfileRevisionDto> response = revisions
            .Select(r => r.ToDto(r.CreatedByUserKey is { } key ? names.GetValueOrDefault(key) : null))
            .ToList();

        return new ServiceResult<IReadOnlyList<KraiProfileRevisionDto>>(ResultType.Success, response);
    }
}
