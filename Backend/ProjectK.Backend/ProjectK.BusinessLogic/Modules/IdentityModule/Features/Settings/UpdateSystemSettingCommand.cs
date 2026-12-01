using ProjectK.BusinessLogic.Modules.IdentityModule.Services;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Settings;

public sealed record UpdateSystemSettingCommand(string Key, string Value) : IRequest<ServiceResult<Unit>>;

internal sealed class UpdateSystemSettingCommandHandler(
    ISystemSettingsService systemSettings)
    : IRequestHandler<UpdateSystemSettingCommand, ServiceResult<Unit>>
{
    public async Task<ServiceResult<Unit>> Handle(UpdateSystemSettingCommand request, CancellationToken cancellationToken)
    {
        await systemSettings.SetValueAsync(request.Key, request.Value, cancellationToken);
        return new ServiceResult<Unit>(ResultType.Success, Unit.Value);
    }
}
