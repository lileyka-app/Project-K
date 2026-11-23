using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Models.NotificationsModule;

namespace ProjectK.Common.Contracts.NotificationsModule;

/// <summary>
/// Hands a problem report to whoever tracks them. GitHub Issues in the cloud; the log when no
/// tracker is configured, so a self-host without a token still keeps what people wrote.
/// </summary>
public interface IProblemReportService
{
    Task<ProblemReportReceiptDto> ReportAsync(ProblemReportModel report, CancellationToken cancellationToken);
}
