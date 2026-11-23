using MediatR;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.DuesModule;
using ProjectK.Common.Models.Shared;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Rules;

internal static class DuesConcessionGrantRules
{
    public static int? Index(QuarterRequest? quarter) =>
        quarter is null ? null : new DuesQuarterModel(quarter.Year, quarter.Number).Index;

}
