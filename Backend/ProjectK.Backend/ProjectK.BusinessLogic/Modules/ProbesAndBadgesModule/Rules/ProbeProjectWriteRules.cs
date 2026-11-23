using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;

/// <summary>The refusals a write to the third probe answers with.</summary>
internal static class ProbeProjectWriteRules
{
    public static ServiceResult<T> Refuse<T>(string code, string message) =>
        ServiceResult<T>.Failure(ResultType.BadRequest, code, message);
}
