using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KurinModule.Features.Group;

public sealed class UpsertGroupCommand : IRequest<ServiceResult<GroupDto>>
{
    public Guid GroupKey { get; set; }
    public string Name { get; set; }
    public Guid KurinKey { get; set; }
    public string? Description { get; set; }

    public UpsertGroupCommand(Guid groupKey, string name, string? description = null)
    {
        GroupKey = groupKey;
        Name = name;
        Description = description;
    }

    public UpsertGroupCommand(string name, Guid kurinKey, string? description = null)
    {
        KurinKey = kurinKey;
        Name = name;
        Description = description;
    }
}

internal sealed class UpsertGroupCommandHandler(
    IUnitOfWork unitOfWork,
    IBlobReadLinkService links,
    IBackendCacheService cache)
    : IRequestHandler<UpsertGroupCommand, ServiceResult<GroupDto>>
{
    public async Task<ServiceResult<GroupDto>> Handle(UpsertGroupCommand request, CancellationToken cancellationToken)
    {
        var description = TextRules.TrimOrNull(request.Description);
        if (description?.Length > 1000)
        {
            return ServiceResult<GroupDto>.Failure(ResultType.BadRequest, KurinErrors.DescriptionTooLong, "Description must be 1000 characters or fewer.");
        }

        var existing = await unitOfWork.Groups.GetByKeyAsync(request.GroupKey, cancellationToken);
        var kurin = await unitOfWork.Kurins.GetByKeyAsync(request.KurinKey, cancellationToken);
        bool isCreated = false;

        if (existing == null)
        {
            if (kurin == null)
            {
                return KurinErrors.NotFound<GroupDto>();
            }

            // A senior kurin has no гуртки at all: its people are told apart by tags.
            if (KurinUladRules.IsSenior(kurin.Branch))
            {
                return ServiceResult<GroupDto>.Failure(ResultType.BadRequest, KurinErrors.NoGroupsInSeniorKurin, "A УСП or УПС kurin has no гуртки.");
            }

            // Create new Group
            existing = new(request.Name, request.KurinKey, description);
            unitOfWork.Groups.Create(existing, cancellationToken);
            isCreated = true;
        }
        else
        {
            // Update existing Group
            request.ApplyTo(existing, DateTime.UtcNow);
            unitOfWork.Groups.Update(existing, cancellationToken);
        }

        var changes = await unitOfWork.SaveChangesAsync(cancellationToken);

        if (changes <= 0)
        {
            return ServiceResult<GroupDto>.Failure(ResultType.InternalServerError, KurinErrors.GroupSaveFailed, "The group was not saved.");
        }

        var response = existing.ToDto(links);
        cache.Invalidate(BackendCacheRules.GroupReads);

        return isCreated
            ? new ServiceResult<GroupDto>(
                ResultType.Created,
                response,
                CreatedAtActionName: "GetByKey",
                CreatedAtRouteValues: new { groupKey = response.GroupKey })
            : new ServiceResult<GroupDto>(ResultType.Success, response);
    }

}
