namespace ProjectK.Common.Dtos.NotificationsModule;

/// <summary>Where the report went, when the tracker gave it an address.</summary>
public sealed record ProblemReportReceiptDto(string? IssueUrl, int? IssueNumber);

/// <summary>Where an uploaded problem-report screenshot can be read.</summary>
public sealed record ScreenshotUploadedDto(string Url);

/// <summary>Body of <c>POST api/feedback/problems</c>.</summary>
public sealed record ReportProblemRequest(
    string? Title,
    string Description,
    string? Steps,
    string? Expected,
    string? Route,
    string? AppVersion,
    IReadOnlyCollection<string>? ScreenshotUrls);
