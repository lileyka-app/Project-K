using ProjectK.Common.Dtos.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;

/// <summary>The probe catalogue as the module shows it.</summary>
internal interface IProbeCatalogService
{
    IReadOnlyList<ProbeSummaryDto> GetProbeSummaries();

    GroupedProbeDto? GetGroupedProbeById(string probeId);
}
