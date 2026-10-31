using Microsoft.AspNetCore.Identity.UI.Services;

namespace AppCoiffure.Infrastructure;

/// <summary>
/// L'application n'envoie pas de courriels (aucun service SMTP configuré).
/// Identity en a besoin pour certaines pages : on journalise au lieu d'envoyer.
/// </summary>
public class LoggingEmailSender(ILogger<LoggingEmailSender> logger) : IEmailSender
{
    public Task SendEmailAsync(string email, string subject, string htmlMessage)
    {
        logger.LogInformation("Courriel non envoyé (aucun service configuré) : « {Subject} »", subject);
        return Task.CompletedTask;
    }
}
