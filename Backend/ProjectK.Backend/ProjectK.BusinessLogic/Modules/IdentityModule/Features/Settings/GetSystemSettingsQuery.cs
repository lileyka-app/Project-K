namespace ProjectK.BusinessLogic.Modules.IdentityModule.Features.Settings;

public sealed record GetSystemSettingsQuery() : IRequest<ServiceResult<Dictionary<string, string>>>;

internal sealed class GetSystemSettingsQueryHandler(
    IUnitOfWork unitOfWork)
    : IRequestHandler<GetSystemSettingsQuery, ServiceResult<Dictionary<string, string>>>
{
    public async Task<ServiceResult<Dictionary<string, string>>> Handle(GetSystemSettingsQuery request, CancellationToken cancellationToken)
    {
        var settingsList = await unitOfWork.SystemSettings.GetAllAsync(cancellationToken);
        var settings = settingsList.ToDictionary(s => s.Key, s => s.Value);
        return new ServiceResult<Dictionary<string, string>>(ResultType.Success, settings);
    }
}
