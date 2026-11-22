namespace ProjectK.Common.Models.KurinModule;

/// <summary>A впорядник's assignment to one of the kurin's гуртки, by their account.</summary>
public sealed record KurinReportSourceMentorModel(Guid MentorUserKey, Guid GroupKey, DateTime? RevokedAtUtc);
