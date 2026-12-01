using FluentValidation;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.TileLayout;

public sealed record ResetTileLayoutCommand(Guid UserKey, string BoardKey) : IRequest<ServiceResult<Unit>>;

internal sealed class ResetTileLayoutCommandValidator : AbstractValidator<ResetTileLayoutCommand>
{
    public ResetTileLayoutCommandValidator()
    {
        RuleFor(command => command.BoardKey)
            .Must(TileBoardRules.All.Contains)
            .WithMessage("Unknown board key.");
    }
}

internal sealed class ResetTileLayoutCommandHandler(
    IUnitOfWork unitOfWork)
    : IRequestHandler<ResetTileLayoutCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(ResetTileLayoutCommand request, CancellationToken cancellationToken)
    {
        // Board key validation lives in ResetTileLayoutCommandValidator (runs in the pipeline).
        var existing = await unitOfWork.UserTileLayouts.GetByBoardAsync(request.UserKey, request.BoardKey, cancellationToken);
        if (existing != null)
        {
            unitOfWork.UserTileLayouts.Delete(existing, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
