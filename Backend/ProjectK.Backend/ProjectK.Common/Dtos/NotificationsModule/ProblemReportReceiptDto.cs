namespace ProjectK.Common.Dtos.NotificationsModule;

/// <summary>Where the report went, when the tracker gave it an address.</summary>
public sealed record ProblemReportReceiptDto(string? IssueUrl, int? IssueNumber);
