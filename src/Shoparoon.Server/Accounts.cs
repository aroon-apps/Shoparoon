using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational.Model;
using Basilisque.Base.Auth.Server.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Shoparoon.DataAccess.EntityFramework.Base;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Shoparoon.Server;

internal static class Accounts
{
    internal static void MapAccounts(this WebApplication app)
    {
        var api = app.MapGroup("/api/account");
        _ = api.MapGet("/", (HttpContext context, IAntiforgery antiforgery) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            var token = antiforgery.GetAndStoreTokens(context).RequestToken!;
            context.Response.Cookies.Append("XSRF-TOKEN", token,
                new CookieOptions { Secure = true, SameSite = SameSiteMode.Strict, Path = "/" });
            return Results.Ok(new
            {
                email = context.User.Identity?.Name,
                userId = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                administrator = context.User.HasClaim("shoparoon:administrator", "true")
            });
        });

        _ = api.MapPost("/login", async (Credentials input, SignInManager<LocalUser> signIn) =>
        {
            if (string.IsNullOrWhiteSpace(input.Email) || input.Email.Length > 256 ||
                input.Password is not { Length: > 0 and <= 256 })
            {
                return Results.Unauthorized();
            }

            var result = await signIn.PasswordSignInAsync(input.Email.Trim(), input.Password, false, true);
            return result.Succeeded ? Results.NoContent() : Results.Unauthorized();
        });
        _ = api.MapPost("/logout", async (SignInManager<LocalUser> signIn) =>
        {
            await signIn.SignOutAsync();
            return Results.NoContent();
        }).RequireAuthorization();

        _ = api.MapPost("/invitations", async (InvitationRequest input, Invitations invitations,
            UserManager<LocalUser> users, CancellationToken cancellationToken) =>
        {
            if (input.Email is not { Length: > 0 and <= 256 } || !new EmailAddressAttribute().IsValid(input.Email))
                return Results.BadRequest();
            var email = input.Email.Trim();
            if (await users.FindByEmailAsync(email) is not null)
                return Results.Conflict();
            await invitations.SendAsync(email, false, null, cancellationToken);
            return Results.NoContent();
        }).RequireAuthorization("Administrator");

        _ = api.MapPost("/register", registerAsync);
        _ = api.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            if (HttpMethods.IsPost(http.Request.Method) &&
                !await http.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(http))
            {
                return Results.BadRequest();
            }

            return await next(context);
        });
    }

    private static async Task<IResult> registerAsync(Registration input, IRegistrationStore store,
        LocalIdentityDbContext identity, UserManager<LocalUser> users, CancellationToken cancellationToken)
    {
        if (input.Token is not { Length: 64 } || input.Password is not { Length: >= 12 and <= 256 })
            return Results.BadRequest();
        var hash = Invitations.Hash(input.Token);
        var invitation = await store.FindAsync(hash, cancellationToken);
        if (invitation is null)
            return Results.BadRequest();

        var user = new LocalUser { UserName = invitation.Email, Email = invitation.Email, EmailConfirmed = true };
        await using var transaction = await identity.Database.BeginTransactionAsync(cancellationToken);
        if (!await store.AcceptAsync(hash, user.Id, cancellationToken))
            return Results.BadRequest();
        if (!(await users.CreateAsync(user, input.Password)).Succeeded)
            return Results.BadRequest();
        if (invitation.IsAdministrator &&
            !(await users.AddClaimAsync(user, new Claim("shoparoon:administrator", "true"))).Succeeded)
        {
            return Results.BadRequest();
        }

        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    internal sealed record Credentials(string Email, string Password);
    internal sealed record InvitationRequest(string Email);
    internal sealed record Registration(string Token, string Password);
}