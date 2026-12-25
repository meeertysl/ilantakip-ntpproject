using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ListingMonitor.Infrastructure.Email;

public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string htmlBody);
    Task<bool> TestConnectionAsync();
}

public class SmtpEmailService : IEmailService
{
    private readonly SmtpSettings _settings;

    public SmtpEmailService(SmtpSettings settings)
    {
        _settings = settings;
    }

    public async Task SendEmailAsync(string to, string subject, string htmlBody)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = htmlBody
        };
        message.Body = bodyBuilder.ToMessageBody();

        using var client = new SmtpClient();
        
        try
        {
            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort, 
                _settings.UseSsl ? SecureSocketOptions.SslOnConnect : 
                _settings.UseStartTls ? SecureSocketOptions.StartTls : 
                SecureSocketOptions.None);

            if (!string.IsNullOrEmpty(_settings.Username))
            {
                await client.AuthenticateAsync(_settings.Username, _settings.Password);
            }

            await client.SendAsync(message);
        }
        finally
        {
            await client.DisconnectAsync(true);
        }
    }

    public async Task<bool> TestConnectionAsync() => await TestConnectionDetailedAsync() == null;

    /// <summary>Bağlantıyı dener; başarılıysa null, değilse kullanıcıya gösterilebilir hata açıklamasını döndürür.</summary>
    public async Task<string?> TestConnectionDetailedAsync()
    {
        using var client = new SmtpClient();

        try
        {
            await client.ConnectAsync(_settings.SmtpHost, _settings.SmtpPort,
                _settings.UseSsl ? SecureSocketOptions.SslOnConnect :
                _settings.UseStartTls ? SecureSocketOptions.StartTls :
                SecureSocketOptions.None);

            if (!string.IsNullOrEmpty(_settings.Username))
            {
                await client.AuthenticateAsync(_settings.Username, _settings.Password);
            }

            await client.DisconnectAsync(true);
            return null;
        }
        catch (MailKit.Security.AuthenticationException ex)
        {
            return "Kimlik doğrulama reddedildi. Gmail için normal şifre değil, 16 haneli \"uygulama şifresi\" gerekir " +
                   "(2 Adımlı Doğrulama açık olmalı).\n\nSunucu yanıtı: " + ex.Message;
        }
        catch (MailKit.Security.SslHandshakeException ex)
        {
            return "Güvenli bağlantı kurulamadı. Port ile güvenlik türünün uyumlu olduğundan emin olun " +
                   "(587 → STARTTLS, 465 → SSL/TLS).\n\nAyrıntı: " + ex.Message;
        }
        catch (System.Net.Sockets.SocketException ex)
        {
            return "Sunucuya ulaşılamadı. Sunucu adını, portu ve internet/güvenlik duvarı ayarlarını kontrol edin.\n\nAyrıntı: " + ex.Message;
        }
        catch (Exception ex)
        {
            return $"{ex.GetType().Name}: {ex.Message}";
        }
    }
}

public class SmtpSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public bool UseSsl { get; set; }
    public bool UseStartTls { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string FromEmail { get; set; } = string.Empty;
}
