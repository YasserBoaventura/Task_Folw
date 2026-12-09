
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using TaskFlow.Application.Interfaces;
using TaskFlow.Application.Interfaces.Services;

namespace TaskFlow.Infrastructure.Email;

public sealed class SmtpEmailService : IEmailService{
    private readonly SmtpSettings _settings;
    private readonly ILogger<SmtpEmailService> _logger;

     public SmtpEmailService(IOptions<SmtpSettings> settings, ILogger<SmtpEmailService> logger){
       
        _settings = settings.Value;
        _logger = logger;
    }


  public async Task SendEmailAsync(string to,string subject,string htmlBody,
        CancellationToken cancellationToken = default){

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

        try
        {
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

            var response = await smtp.SendAsync(
                message,
                cancellationToken);

            _logger.LogInformation(
                "SMTP aceitou a mensagem para {Email}. Resposta: {Response}",
                to,
                response);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Erro ao enviar email para {Email}",
                to);

            throw;
        }
        finally
        {
            if (smtp.IsConnected)
            {
                await smtp.DisconnectAsync(
                    true,
                    CancellationToken.None);
            }
        }
    }
   
}