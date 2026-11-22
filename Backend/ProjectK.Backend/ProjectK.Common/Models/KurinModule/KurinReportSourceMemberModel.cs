using ProjectK.Common.Enums.Shared;

namespace ProjectK.Common.Models.KurinModule;

/// <summary>
/// A person as the kurin's report reads them: their record, ступені, перестороги, відзначення and
/// offices, every kurin's alike. Values only, so the report never holds the member module's entities.
/// </summary>
public sealed record KurinReportSourceMemberModel(
    Guid MemberKey,
    Guid? UserKey,
    string FirstName,
    string? MiddleName,
    string LastName,
    string Email,
    string PhoneNumber,
    DateOnly DateOfBirth,
    string? Address,
    string? School,
    string? ProfilePhotoBlobName,
    PlastLevel? LatestPlastLevel,
    IReadOnlyList<KurinReportPlastLevelModel> Levels,
    IReadOnlyList<KurinReportSourceWarningModel> Warnings,
    IReadOnlyList<KurinReportSourceAwardModel> Awards,
    IReadOnlyList<KurinReportSourceOfficeModel> Offices);
