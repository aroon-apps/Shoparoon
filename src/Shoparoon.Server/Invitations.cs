using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Base;
using System.Security.Cryptography;
using System.Text;

namespace Shoparoon.Server;

internal sealed class Invitations
{
    private readonly IRegistrationStore _store;
    private readonly IConfiguration _configuration;
    private readonly IWebHostEnvironment _environment;

    public Invitations(IRegistrationStore store, IConfiguration configuration, IWebHostEnvironment environment)
    {
        _store = store;
        _configuration = configuration;
        _environment = environment;
    }

    internal static string Hash(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }

    internal async Task InitializeAsync()
    {
        var email = _configuration["Shoparoon:AdministratorEmail"];
        if (string.IsNullOrWhiteSpace(email))
            return;

        var existing = await _store.GetAdministratorAsync(default);
        if (existing?.AcceptedBy is not null)
            return;
        if (existing is not null && !string.Equals(existing.Email, email, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The initial administrator address is already reserved.");

        await SendAsync(email, true, existing, default);
    }

    internal async Task SendAsync(string email, bool administrator, RegistrationInvitation? existing, CancellationToken cancellationToken)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var hash = Hash(token);
        var invitation = existing ?? new RegistrationInvitation
        {
            Email = email,
            IsAdministrator = administrator,
            TokenHash = hash
        };
        invitation.TokenHash = hash;
        invitation.ExpiresAt = DateTimeOffset.UtcNow.AddHours(24);
        await _store.SaveAsync(invitation, cancellationToken);

        await sendEmailAsync(email, Messages.InvitationSubject, string.Format(Messages.InvitationBody, invitationLink("invite", token)), cancellationToken);
    }

    internal Task SendListInvitationAsync(string email, string name, string token, CancellationToken cancellationToken)
    {
        return sendEmailAsync(email, Messages.ListSubject, string.Format(Messages.ListBody, name, invitationLink("list", token)), cancellationToken);
    }

    private Uri invitationLink(string kind, string token)
    {
        var origin = new Uri(_configuration["Shoparoon:Origin"] ?? throw new InvalidOperationException("Missing public origin."));
        if (origin.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("The public origin must use HTTPS.");

        return new Uri(origin, "/#" + kind + "=" + token);
    }

    private async Task sendEmailAsync(string email, string subject, string body, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_configuration["Mail:From"] ?? "Shoparoon <no-reply@shoparoon.test>"));
        message.To.Add(new MailboxAddress("", email));
        message.Subject = subject;
        message.Body = new TextPart("plain") { Text = body };

        using var client = new SmtpClient();
        var host = _configuration["Mail:Host"] ?? throw new InvalidOperationException("Missing SMTP host.");
        var port = _configuration.GetValue<int>("Mail:Port");
        var localMail = _environment.IsDevelopment() || (_environment.IsEnvironment("Testing") && host == "mailpit");
        await client.ConnectAsync(host, port, localMail ? SecureSocketOptions.None : SecureSocketOptions.StartTls, cancellationToken);
        if (_configuration["Mail:Username"] is { } username)
        {
            await client.AuthenticateAsync(username, _configuration["Mail:Password"]
                ?? throw new InvalidOperationException("Missing SMTP password."), cancellationToken);
        }

        _ = await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}