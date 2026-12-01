namespace ProjectK.BusinessLogic.Modules.DuesModule.Models;

/// <summary>Where a person's вкладка is kept: a гурток's box, or with no <see cref="GroupKey"/> the kurin's own.</summary>
internal sealed record CashBoxKeyModel(Guid KurinKey, Guid? GroupKey);
