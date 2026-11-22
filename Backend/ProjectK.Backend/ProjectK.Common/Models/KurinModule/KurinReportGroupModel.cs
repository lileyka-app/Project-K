namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportGroupModel(
    Guid GroupKey,
    string Name,
    string? Description,
    string? SilhouetteUrl,
    byte[]? SilhouetteBytes,
    IReadOnlyList<string> MentorNames,
    IReadOnlyList<KurinReportGroupMemberModel> Members);
