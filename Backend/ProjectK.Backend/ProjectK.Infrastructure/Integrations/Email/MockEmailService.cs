using Microsoft.Extensions.Logging;
using ProjectK.Common.Contracts.NotificationsModule;

namespace ProjectK.Infrastructure.Integrations.Email;

public partial class MockEmailService(ILogger<MockEmailService> logger) : IEmailService
{
    public Task SendEmailAsync(string to, string subject, string body, CancellationToken cancellationToken = default)
    {
        LogMockEmail(logger, to, subject, body);
        return Task.CompletedTask;
    }

    public Task SendAccountInvitationEmailAsync(string to, string token, CancellationToken cancellationToken = default)
    {
        var body = $"Ваш токен запрошення: {token}";
        return SendEmailAsync(to, "Лілейка · запрошення до системи", body, cancellationToken);
    }

    public Task SendPasswordResetEmailAsync(string to, string token, CancellationToken cancellationToken = default)
    {
        var body = $"Ваш токен відновлення пароля: {token}";
        return SendEmailAsync(to, "Лілейка · відновлення пароля", body, cancellationToken);
    }

    public Task SendEmailChangeConfirmationEmailAsync(string to, string currentEmail, string confirmationUrl, CancellationToken cancellationToken = default)
    {
        var body = $"Підтвердження зміни пошти з {currentEmail}: {confirmationUrl}";
        return SendEmailAsync(to, "Лілейка · підтвердження зміни пошти", body, cancellationToken);
    }

    public Task SendWaitlistSubmittedEmailAsync(string to, string applicantName, string? claimedKurin, CancellationToken cancellationToken = default)
    {
        var body = $"Нова заявка: {applicantName}, {claimedKurin ?? "курінь не вказано"}";
        return SendEmailAsync(to, "Лілейка · нова заявка на розгляд", body, cancellationToken);
    }

    public Task SendUladChangeEmailAsync(string to, string kurin, string wanted, CancellationToken cancellationToken = default)
    {
        var body = $"Запит на улади й числа: {kurin} → {wanted}";
        return SendEmailAsync(to, "Лілейка · запит на улади й числа", body, cancellationToken);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "[MOCK EMAIL] To: {To}, Subject: {Subject}, Body: {Body}")]
    private static partial void LogMockEmail(ILogger logger, string to, string subject, string body);
}
