# Shoparoon

Shoparoon is the shopping list app in the Aroon suite. The development build provides an installable English and German PWA, invitation-only accounts, shared lists and offline editing.

## Shopping

Create a list and enter an item such as `2 l Milk`. Tap a row to check it off. Swipe left to save it for next time or right to choose a destination list. Long-press an open item to select multiple rows. The item menu provides editing and selection without gestures.

The **Open** tab shows the current shopping list. The **Saved & bought** tab groups deferred items above purchased items. Tap a row to return it to Open. Finishing a shopping trip moves purchased items into history, restores deferred items with their details and leaves other open items untouched. Adding an item from history reuses its last quantity and department.

List owners can invite readers or editors by email. The recipient signs in with the invited address and accepts the link. An account invitation from the administrator is required separately for new users. List membership does not grant administrator privileges.

Install the PWA from a supported browser over HTTPS. Open your lists online once before using them offline. The service worker caches the application shell. IndexedDB stores lists and pending changes per account. The application retries pending operations when connectivity returns and refreshes shared lists every 12 seconds while visible. A rejected change shows a warning and refreshes the server state. List pins and the last selected list are stored on the current device.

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