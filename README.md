# Shoparoon

Shoparoon is the shopping list app in the Aroon suite. The current development build provides invitation-only accounts, administrator setup and an English and German sign-in UI. Shopping lists and offline editing are planned.

## Local development

Install the .NET 11 SDK, Node.js 26 with npm, and Docker Desktop or a compatible container runtime. Start the Docker engine. Use a trusted ASP.NET Core development HTTPS certificate.

Run the following command from the repository root:

```powershell
dotnet run --project src/Shoparoon.AppHost --launch-profile https
```

The server build installs frontend dependencies when needed and builds both language variants. The Aspire dashboard provides links to the server, pgAdmin and the Mailpit inbox. PostgreSQL uses a persistent Docker volume. Mailpit captures mail locally.

1. Open the **inbox** endpoint of the **mailpit** resource.
2. Open the invitation to `admin@shoparoon.test` and follow the link. Set a password of at least 12 characters.
3. Sign in with that address and password. The first account is the administrator.
4. Send an invitation to another test address. Open the new message in Mailpit and use a separate browser session to create the account.

The setup email goes only to the configured administrator. A restart before setup completes issues a replacement link. After activation, subsequent starts preserve the administrator and do not send another setup link. Opening a link alone does not consume it. Successful registration consumes the token and confirms the invited address. Invitations expire after 24 hours. An administrator may invite users. Ordinary users cannot grant access.

The development host uses a test address, local SMTP and ephemeral OpenIddict keys. Keep the development environment private. For a real deployment, configure a public HTTPS origin, administrator email, production SMTP with STARTTLS, persistent data protection keys and signing and encryption certificates. The production deployment and backup procedure are still pending.

## Build and test

```powershell
dotnet build Shoparoon.slnx
npm --prefix src/Shoparoon.Web test -- --watch=false
```

The Angular build uses the checked-in lockfile. Run `npm ci` in the web project after changing the lockfile. The server serves both language variants from the same origin as the API. Use `/en/` or `/de/` to choose a language.

## Project structure

- **Shoparoon.AppHost** orchestrates the local environment with Aspire.
- **Shoparoon.Server** hosts the API, cookie sessions, email delivery and the Angular app.
- **Shoparoon.Core** contains application models.
- **Shoparoon.DataAccess.EntityFramework.Base** defines persistence contracts.
- **Shoparoon.DataAccess.EntityFramework.Relational** contains relational models and stores.
- **Shoparoon.DataAccess.EntityFramework.PostgreSQL** registers the provider and owns its migrations.
- **Shoparoon.Web** contains the Angular Material frontend and translation catalogs.

Base.Auth provides the local Identity store, password hashing and sign-in manager. The browser uses a secure session cookie and antiforgery protection. Registration stores only a hash of the invitation token. Account creation and token redemption share a database transaction.

Use English for repository content and source messages. German translations live in the Angular XLIFF catalog and .NET satellite resources.

## License

Shoparoon is source-available under the [Elastic License 2.0](LICENSE). See [CONTRIBUTING.md](CONTRIBUTING.md) for the current contribution policy.
