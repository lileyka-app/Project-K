namespace ProjectK.Common.Models.KurinModule;

public sealed record KurinReportKurinModel(
    Guid KurinKey,
    int? Number,
    string? Stanytsia,
    string? RegionOrCountry,
    string? NamedAfter,
    string? Description,
    string? SeniorBranches = null)
{
    /// <summary>A УСП or УПС kurin: named by its own name and its гілки, with no УПЮ number plate.</summary>
    public bool IsSenior => SeniorBranches is not null;
}
