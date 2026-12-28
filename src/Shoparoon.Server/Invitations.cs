using System.Security.Cryptography;
using System.Text;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Base;

namespace Shoparoon.Server;

internal sealed class Invitations(IRegistrationStore store, IConfiguration configuration, IWebHostEnvironment environment)
{
    internal static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    internal async Task InitializeAsync()
    {
        var email = configuration["Shoparoon:AdministratorEmail"];
        if (string.IsNullOrWhiteSpace(email))
            return;

        var existing = await store.GetAdministratorAsync(default);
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
        await store.SaveAsync(invitation, cancellationToken);

        var origin = new Uri(configuration["Shoparoon:Origin"] ?? throw new InvalidOperationException("Missing public origin."));
        if (origin.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("The public origin must use HTTPS.");

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(configuration["Mail:From"] ?? "Shoparoon <no-reply@shoparoon.test>"));
        message.To.Add(new MailboxAddress("", email));
        message.Subject = Messages.InvitationSubject;
        message.Body = new TextPart("plain")
        {
            Text = string.Format(Messages.InvitationBody, new Uri(origin, "/#invite=" + token))
        };

        using var client = new SmtpClient();
        var host = configuration["Mail:Host"] ?? throw new InvalidOperationException("Missing SMTP host.");
        var port = configuration.GetValue<int>("Mail:Port");
        await client.ConnectAsync(host, port, environment.IsDevelopment() ? SecureSocketOptions.None : SecureSocketOptions.StartTls, cancellationToken);
        if (configuration["Mail:Username"] is { } username)
            await client.AuthenticateAsync(username, configuration["Mail:Password"] ??
                throw new InvalidOperationException("Missing SMTP password."), cancellationToken);
        await client.SendAsync(FormatOptions.Default, new SmtpSendRequest(message), cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
