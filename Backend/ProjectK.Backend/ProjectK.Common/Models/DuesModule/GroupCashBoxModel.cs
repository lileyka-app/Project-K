namespace ProjectK.Common.Models.DuesModule;

/// <summary>A гурток's box, and the transfers to the kurin that have not been confirmed yet.</summary>
public sealed record GroupCashBoxModel(Guid GroupKey, CashBoxModel Box, decimal InTransit);
