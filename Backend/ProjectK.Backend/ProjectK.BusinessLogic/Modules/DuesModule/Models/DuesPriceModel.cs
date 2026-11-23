using ProjectK.Common.Entities.DuesModule;
using ProjectK.Common.Models.DuesModule;

namespace ProjectK.BusinessLogic.Modules.DuesModule.Models;

/// <summary>A quarter's price for one person, with the пільга of the край that set it, if one did.</summary>
internal sealed record DuesPriceModel(DuesAmountModel Amount, DuesConcessionGrant? Grant, DuesAmountModel WithoutGrants);
