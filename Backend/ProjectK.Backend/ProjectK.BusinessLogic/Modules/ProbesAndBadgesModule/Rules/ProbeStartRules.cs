using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.Common.Enums.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;

/// <summary>What signing or moving a probe answers when <see cref="IMemberProbeSequenceService.CanStartAsync"/> says no.</summary>
internal static class ProbeStartRules
{
    public static ServiceResult<T>? Of<T>(ProbeStart start) => start switch
    {
        ProbeStart.NotInSequence => ServiceResult<T>.Failure(
            ResultType.Conflict, ProbesAndBadgesErrors.ProbeNotInLine, "This probe is not one the member walks: it belongs to another edition of the programme."),
        ProbeStart.WaitsForPrevious => ServiceResult<T>.Failure(
            ResultType.Conflict, ProbesAndBadgesErrors.ProbeWaitsForPrevious, "This probe opens once the one before it is closed."),
        _ => null
    };
}
