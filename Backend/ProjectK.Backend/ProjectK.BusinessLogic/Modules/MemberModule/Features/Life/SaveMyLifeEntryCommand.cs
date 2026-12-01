using FluentValidation;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Entities.MemberModule;
using ProjectK.Common.Enums.MemberModule;

namespace ProjectK.BusinessLogic.Modules.MemberModule.Features.Life;

/// <summary>Writes a line of the life story; a <paramref name="Key"/> changes an existing one.</summary>
public sealed record SaveMyLifeEntryCommand(Guid? Key, SaveLifeEntryRequest Entry) : IRequest<ServiceResult<MemberLifeEntryDto>>;

internal sealed class SaveMyLifeEntryCommandValidator : AbstractValidator<SaveMyLifeEntryCommand>
{
    public SaveMyLifeEntryCommandValidator()
    {
        RuleFor(c => c.Entry).NotNull();
        RuleFor(c => c.Entry.Kind).IsInEnum();
        RuleFor(c => c.Entry.Course).NotNull().IsInEnum().When(c => c.Entry.Kind == LifeEntryKind.Training);
        RuleFor(c => c.Entry.Title).NotEmpty()
            .When(c => c.Entry.Kind != LifeEntryKind.Training || c.Entry.Course == TrainingCourse.Other);
        RuleFor(c => c.Entry.Title).MaximumLength(MemberLifeEntry.TitleMaxLength);
        RuleFor(c => c.Entry.Number).InclusiveBetween(1, 9999).When(c => c.Entry.Number.HasValue);
        RuleFor(c => c.Entry.StartDate).NotEqual(default(DateOnly));
        RuleFor(c => c.Entry.EndDate).GreaterThanOrEqualTo(c => c.Entry.StartDate).When(c => c.Entry.EndDate.HasValue);
        RuleFor(c => c.Entry.Place).MaximumLength(MemberLifeEntry.PlaceMaxLength);
        RuleFor(c => c.Entry.Commandant).MaximumLength(MemberLifeEntry.PersonMaxLength);
        RuleFor(c => c.Entry.Role).MaximumLength(MemberLifeEntry.RoleMaxLength);
    }
}

internal sealed class SaveMyLifeEntryCommandHandler(
    ICurrentMember owner,
    IUnitOfWork unitOfWork)
    : IRequestHandler<SaveMyLifeEntryCommand, ServiceResult<MemberLifeEntryDto>>
{
    public async Task<ServiceResult<MemberLifeEntryDto>> Handle(SaveMyLifeEntryCommand request, CancellationToken cancellationToken)
    {
        if (await owner.MemberKeyAsync(cancellationToken) is not { } memberKey)
        {
            return ServiceResult<MemberLifeEntryDto>.Failure(ResultType.Forbidden, MemberErrors.NoOwnCard, "No person stands behind this account.");
        }

        MemberLifeEntry entry;
        if (request.Key is { } key)
        {
            // Someone else's entry answers as missing: whether it exists is not the caller's to learn.
            if (await unitOfWork.MemberLifeEntries.GetOwnAsync(memberKey, key, cancellationToken) is not { } own)
            {
                return ServiceResult<MemberLifeEntryDto>.Failure(ResultType.NotFound, MemberErrors.LifeEntryNotFound, "No such entry in your life story.");
            }

            entry = own;
            LifeMapping.Apply(entry, request.Entry);
            entry.UpdatedDate = DateTime.UtcNow;
            unitOfWork.MemberLifeEntries.Update(entry, cancellationToken);
        }
        else
        {
            var count = (await unitOfWork.MemberLifeEntries.GetForMemberAsync(memberKey, cancellationToken)).Count;
            if (count >= LifeMapping.MaxPerPerson)
            {
                return ServiceResult<MemberLifeEntryDto>.Failure(ResultType.BadRequest, MemberErrors.LifeStoryFull, "The life story holds no more entries.");
            }

            entry = new MemberLifeEntry { MemberKey = memberKey };
            LifeMapping.Apply(entry, request.Entry);
            unitOfWork.MemberLifeEntries.Create(entry, cancellationToken);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return new ServiceResult<MemberLifeEntryDto>(ResultType.Success, LifeMapping.ToDto(entry));
    }
}
