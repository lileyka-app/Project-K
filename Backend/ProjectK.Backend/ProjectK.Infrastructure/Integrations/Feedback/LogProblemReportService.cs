using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Models.NotificationsModule;

namespace ProjectK.Infrastructure.Integrations.Feedback;

/// <summary>
/// What runs when no tracker token is configured: the report is written to the log in the same
/// shape it would have had as an issue, so a self-host owner reading the log gets the whole thing.
/// </summary>
public sealed partial class LogProblemReportService : IProblemReportService
{
    private readonly ILogger<LogProblemReportService> _logger;
    private readonly string? _apiVersion;

    public LogProblemReportService(ILogger<LogProblemReportService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _apiVersion = configuration["ReleaseInfo:Version"];
    }

    public Task<ProblemReportReceiptDto> ReportAsync(ProblemReportModel report, CancellationToken cancellationToken)
    {
        LogUntrackedProblemReport(_logger, report.Title, GitHubIssueBodyRules.Compose(report, _apiVersion));

        return Task.FromResult(new ProblemReportReceiptDto(null, null));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Problem report (no tracker configured): {Title}\n{Body}")]
    private static partial void LogUntrackedProblemReport(ILogger logger, string title, string body);
}
