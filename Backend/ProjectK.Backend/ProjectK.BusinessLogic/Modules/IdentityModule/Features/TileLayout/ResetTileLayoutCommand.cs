using FluentValidation;
using MediatR;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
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

internal sealed class ResetTileLayoutCommandHandler : IRequestHandler<ResetTileLayoutCommand, ServiceResult<Unit>>
{
    private readonly IUnitOfWork _unitOfWork;

    public ResetTileLayoutCommandHandler(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ServiceResult<Unit>> Handle(ResetTileLayoutCommand request, CancellationToken cancellationToken)
    {
        // Board key validation lives in ResetTileLayoutCommandValidator (runs in the pipeline).
        var existing = await _unitOfWork.UserTileLayouts.GetByBoardAsync(request.UserKey, request.BoardKey, cancellationToken);
        if (existing != null)
        {
            _unitOfWork.UserTileLayouts.Delete(existing, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
