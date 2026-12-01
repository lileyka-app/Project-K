using FluentValidation;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Features.Kurin;

/// <summary>
/// Sets when the kurin's вкладка falls due: наперед or за пройдений квартал. Charges already made
/// stay; the next read of the box charges by the new choice, and a quarter is never charged twice.
/// </summary>
public sealed record SetKurinDuesSettingsCommand(Guid KurinKey, DuesChargeTiming ChargeTiming) : IRequest<ServiceResult<Unit>>;

internal sealed class SetKurinDuesSettingsCommandValidator : AbstractValidator<SetKurinDuesSettingsCommand>
{
    public SetKurinDuesSettingsCommandValidator()
    {
        RuleFor(c => c.KurinKey).NotEmpty();
        RuleFor(c => c.ChargeTiming).IsInEnum();
    }
}

internal sealed class SetKurinDuesSettingsCommandHandler(
    IUnitOfWork dues,
    ICurrentUserContext currentUser)
    : IRequestHandler<SetKurinDuesSettingsCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(SetKurinDuesSettingsCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.KurinKey != request.KurinKey)
        {
            return DuesErrors.Refused<Unit>();
        }

        var settings = await dues.KurinDuesSettings.GetForKurinAsync(request.KurinKey, cancellationToken);
        if (settings is null)
        {
            settings = new KurinDuesSettings { KurinKey = request.KurinKey };
            dues.KurinDuesSettings.Create(settings);
        }

        settings.ChargeTiming = request.ChargeTiming;
        settings.SetByUserKey = currentUser.UserId;
        await dues.SaveChangesAsync(cancellationToken);

        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
