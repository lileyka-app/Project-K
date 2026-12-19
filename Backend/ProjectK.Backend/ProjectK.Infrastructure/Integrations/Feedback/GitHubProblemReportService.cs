using System.Diagnostics.CodeAnalysis;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Dtos.NotificationsModule;
using ProjectK.Common.Models.NotificationsModule;
using ProjectK.Common.Options.NotificationsModule;

namespace ProjectK.Infrastructure.Integrations.Feedback;

/// <summary>
/// Opens a GitHub issue per report with a token that lives only on the server. The person never
/// touches GitHub and never sees the token; the issue carries no name or e-mail, only the opaque
/// account key so the maintainer can look the reporter up.
/// </summary>
public sealed partial class GitHubProblemReportService : IProblemReportService
{
    private readonly HttpClient _http;
    private readonly GitHubFeedbackOptions _options;
    private readonly string? _apiVersion;
    private readonly ILogger<GitHubProblemReportService> _logger;

    [SuppressMessage("Major Code Smell", "S1075:URIs should not be hardcoded",
        Justification = "The trailing slash lets relative request paths resolve under a BaseUrl that has a path of its own.")]
    public GitHubProblemReportService(
        HttpClient http,
        IOptions<FeedbackOptions> options,
        IConfiguration configuration,
        ILogger<GitHubProblemReportService> logger)
    {
        _http = http;
        _options = options.Value.GitHub;
        _apiVersion = configuration["ReleaseInfo:Version"];
        _logger = logger;

        _http.BaseAddress ??= new Uri(_options.BaseUrl.TrimEnd('/') + '/');
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("Lileyka", _apiVersion ?? "dev"));
        _http.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _options.Token);
    }

    public async Task<ProblemReportReceiptDto> ReportAsync(ProblemReportModel report, CancellationToken cancellationToken)
    {
        var labels = _options.Labels
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var payload = new NewIssue(report.Title, GitHubIssueBodyRules.Compose(report, _apiVersion), labels);
        using var response = await _http.PostAsJsonAsync($"repos/{_options.Repository}/issues", payload, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var detail = await response.Content.ReadAsStringAsync(cancellationToken);
            LogGitHubRefusedTheIssue(_logger, (int)response.StatusCode, Truncate(detail));
            throw new InvalidOperationException($"GitHub answered {(int)response.StatusCode}.");
        }

        var issue = await response.Content.ReadFromJsonAsync<CreatedIssue>(cancellationToken);
        LogProblemReportBecameIssue(_logger, issue?.Number);
        return new ProblemReportReceiptDto(issue?.HtmlUrl, issue?.Number);
    }

    private static string Truncate(string text) => text.Length <= 500 ? text : text[..500] + "…";

    private sealed record NewIssue(
        [property: JsonPropertyName("title")] string Title,
        [property: JsonPropertyName("body")] string Body,
        [property: JsonPropertyName("labels")] string[] Labels);

    private sealed record CreatedIssue(
        [property: JsonPropertyName("number")] int Number,
        [property: JsonPropertyName("html_url")] string HtmlUrl);

    [LoggerMessage(Level = LogLevel.Error, Message = "GitHub refused the issue: {Status}. {Detail}")]
    private static partial void LogGitHubRefusedTheIssue(ILogger logger, int status, string detail);

    [LoggerMessage(Level = LogLevel.Information, Message = "Problem report became issue #{Number}.")]
    private static partial void LogProblemReportBecameIssue(ILogger logger, int? number);
}
