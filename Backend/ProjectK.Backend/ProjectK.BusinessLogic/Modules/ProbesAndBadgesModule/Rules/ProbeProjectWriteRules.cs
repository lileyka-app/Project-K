using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;

/// <summary>The refusals a write to the third probe answers with.</summary>
internal static class ProbeProjectWriteRules
{
    public static ServiceResult<T> Refuse<T>(string code, string message) =>
        ServiceResult<T>.Failure(ResultType.BadRequest, code, message);

    /// <summary>The third probe's files would outgrow what one person may store.</summary>
    public static ServiceResult<ThirdProbeDto> StorageFull() =>
        Refuse<ThirdProbeDto>(
            ProbesAndBadgesErrors.StorageFull, $"The third probe's files would take more than {ProbeProjectRules.MaxStoredBytes / (1024 * 1024)} MB.");
}
