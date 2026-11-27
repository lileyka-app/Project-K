using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.BranchRequest;

/// <summary>The request one kurin is waiting on, if any; read by its settings.</summary>
public sealed record GetUladChangeQuery(Guid KurinKey) : IRequest<ServiceResult<UladChangeDto?>>;

internal sealed class GetUladChangeQueryHandler
    : IRequestHandler<GetUladChangeQuery, ServiceResult<UladChangeDto?>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly UladChangeRequesterService _requesters;

    public GetUladChangeQueryHandler(IUnitOfWork unitOfWork, UserManager<AppUser> userManager, UladChangeRequesterService requesters)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _requesters = requesters;
    }

    public async Task<ServiceResult<UladChangeDto?>> Handle(GetUladChangeQuery request, CancellationToken cancellationToken)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        if (kurin is null)
        {
            return ServiceResult<UladChangeDto?>.Failure(ResultType.NotFound, KurinErrors.KurinNotFound, "Kurin not found.");
        }

        var open = await _unitOfWork.UladChanges.GetPendingForKurinAsync(request.KurinKey, cancellationToken);
        return new ServiceResult<UladChangeDto?>(
            ResultType.Success,
            open is null ? null : open.ToDto(kurin, await _requesters.NameOfAsync(open)));
    }
}
