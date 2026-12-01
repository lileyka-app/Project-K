using FluentValidation;
using ProjectK.BusinessLogic.Modules.IdentityModule.Rules;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Duties;

/// <summary>
/// Takes one duty off the person's own «Справи» as it is now. Hiding it again records its size anew,
/// so it stays hidden until it outgrows that. Nobody else's list changes.
/// </summary>
public sealed record DismissDutyCommand(string Key, string Fingerprint) : IRequest<ServiceResult<Unit>>;

internal sealed class DismissDutyCommandValidator : AbstractValidator<DismissDutyCommand>
{
    public DismissDutyCommandValidator()
    {
        RuleFor(c => c.Key).Must(DutyDismissalRules.IsKey).WithMessage("Not a duty key.");
        RuleFor(c => c.Fingerprint).NotEmpty().MaximumLength(DismissedDuty.FingerprintMaxLength);
    }
}

internal sealed class DismissDutyCommandHandler(
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser,
    TimeProvider time)
    : IRequestHandler<DismissDutyCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(DismissDutyCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } userKey || userKey == Guid.Empty)
        {
            return IdentityErrors.SignInRequired<Unit>();
        }

        var now = time.GetUtcNow().UtcDateTime;
        var standing = (await unitOfWork.DismissedDuties.GetToChangeAsync(userKey, request.Key, cancellationToken)).FirstOrDefault();
        if (standing is null)
        {
            unitOfWork.DismissedDuties.Create(new DismissedDuty
            {
                UserKey = userKey,
                DutyKey = request.Key,
                Fingerprint = request.Fingerprint,
                DismissedAtUtc = now
            }, cancellationToken);
        }
        else
        {
            standing.Fingerprint = request.Fingerprint;
            standing.DismissedAtUtc = now;
            unitOfWork.DismissedDuties.Update(standing, cancellationToken);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DuplicateRowException)
        {
            // The same duty hidden twice at once, from two tabs: one row stands, which is all that was asked.
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
