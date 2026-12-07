
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.Infrastructure.Email;

public class SmtpEmailService : IEmailService
{
    private readonly SmtpSettings _settings;

    public SmtpEmailService(IOptions<SmtpSettings> settings){
       
        _settings = settings.Value;
    }


 
public async Task SendEmailAsync(
    string to,
    string subject,
    string htmlBody,
    CancellationToken cancellationToken = default)
{
    var message = new MimeMessage();

    message.From.Add(new MailboxAddress(
        _settings.SenderName,
        _settings.SenderEmail));

    message.To.Add(MailboxAddress.Parse(to));
    message.Subject = subject;

    message.Body = new BodyBuilder
    {
        HtmlBody = htmlBody
    }.ToMessageBody();

    using var smtp = new SmtpClient();

    // Solução temporária para o problema de verificação de revogação SSL
    smtp.CheckCertificateRevocation = false;

    await smtp.ConnectAsync(
        _settings.Host,
        _settings.Port,
        SecureSocketOptions.StartTls,
        cancellationToken);

    await smtp.AuthenticateAsync(
        _settings.Username,
        _settings.Password,
        cancellationToken);

    // Não faças cast para ISendRequest!
    await smtp.SendAsync(message, cancellationToken);

    await smtp.DisconnectAsync(true, cancellationToken);
}
   
}