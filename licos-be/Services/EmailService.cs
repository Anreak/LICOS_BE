using licos_be.Interfaces.IServices;
using System.Net;
using System.Net.Mail;

public class EmailService : IEmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    private bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return false;

        try
        {
            var addr = new MailAddress(email.Trim());
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        var fromEmail = _config["Email:From"];
        var displayName = _config["Email:DisplayName"];

        // validate FROM
        if (!IsValidEmail(fromEmail))
        {
            Console.WriteLine($" INVALID FROM EMAIL: {fromEmail}");
            return;
        }

        // validate TO
        if (!IsValidEmail(to))
        {
            Console.WriteLine($" INVALID TO EMAIL: {to}");
            return;
        }

        var smtpClient = new SmtpClient(_config["Email:SmtpHost"])
        {
            Port = int.Parse(_config["Email:SmtpPort"]),
            Credentials = new NetworkCredential(
                _config["Email:Username"],
                _config["Email:Password"]
            ),
            EnableSsl = true
        };

        var mailMessage = new MailMessage
        {
            From = new MailAddress(fromEmail!, displayName), 
            Subject = subject,
            Body = body,
            IsBodyHtml = true
        };

        mailMessage.To.Add(new MailAddress(to.Trim()));

        try
        {
            await smtpClient.SendMailAsync(mailMessage);
            Console.WriteLine($" Email sent to: {to}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($" EMAIL SEND FAIL: {ex.Message}");
        }
    }


}