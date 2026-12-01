using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Models.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Rules;

internal static class DuesConcessionGrantRules
{
    public static int? Index(QuarterRequest? quarter) =>
        quarter is null ? null : new DuesQuarterModel(quarter.Year, quarter.Number).Index;

}
