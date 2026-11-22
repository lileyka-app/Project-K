namespace ProjectK.Common.Models.DuesModule;

/// <summary>
/// The kurin's own box and how each гурток stands with it. <see cref="DuesCashBoxModel.ToForward"/> is
/// <see cref="ToStanytsia"/> and <see cref="ToKrai"/> together.
/// </summary>
public sealed record KurinDuesBoxModel(DuesCashBoxModel Box, IReadOnlyList<GroupHandoverModel> Handovers, decimal ToStanytsia = 0, decimal ToKrai = 0);
