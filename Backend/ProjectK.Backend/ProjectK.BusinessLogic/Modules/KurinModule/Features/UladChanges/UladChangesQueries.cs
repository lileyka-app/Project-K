using MediatR;
using Microsoft.AspNetCore.Identity;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using KurinEntity = ProjectK.Common.Entities.KurinModule.Kurin;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.UladChanges;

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

/// <summary>The administrators' inbox beside the applications: every request still waiting and the latest settled ones, newest first.</summary>
public sealed record GetUladChangesQuery : IRequest<ServiceResult<IReadOnlyList<UladChangeDto>>>;

internal sealed class GetUladChangesQueryHandler
    : IRequestHandler<GetUladChangesQuery, ServiceResult<IReadOnlyList<UladChangeDto>>>
{
    /// <summary>How many settled requests the inbox keeps showing under the waiting ones.</summary>
    public const int SettledShown = 50;

    private readonly IUnitOfWork _unitOfWork;
    private readonly UserManager<AppUser> _userManager;
    private readonly UladChangeRequesterService _requesters;

    public GetUladChangesQueryHandler(IUnitOfWork unitOfWork, UserManager<AppUser> userManager, UladChangeRequesterService requesters)
    {
        _unitOfWork = unitOfWork;
        _userManager = userManager;
        _requesters = requesters;
    }

    public async Task<ServiceResult<IReadOnlyList<UladChangeDto>>> Handle(GetUladChangesQuery request, CancellationToken cancellationToken)
    {
        var requests = await _unitOfWork.UladChanges.GetInboxAsync(SettledShown, cancellationToken);
        var responses = new List<UladChangeDto>(requests.Count);

        // A kurin asks again and again, by the same person: each is read once, not once a row.
        var kurins = new Dictionary<Guid, KurinEntity?>();
        var names = new Dictionary<Guid, string?>();
        foreach (var asked in requests)
        {
            if (!kurins.TryGetValue(asked.KurinKey, out var kurin))
            {
                kurin = kurins[asked.KurinKey] = await _unitOfWork.Kurins.GetByKeyAsync(asked.KurinKey, cancellationToken);
            }

            if (kurin is null)
            {
                continue;
            }

            if (!names.TryGetValue(asked.RequestedByUserKey, out var name))
            {
                name = names[asked.RequestedByUserKey] = await _requesters.NameOfAsync(asked);
            }

            responses.Add(asked.ToDto(kurin, name));
        }

        return new ServiceResult<IReadOnlyList<UladChangeDto>>(ResultType.Success, responses);
    }
}
