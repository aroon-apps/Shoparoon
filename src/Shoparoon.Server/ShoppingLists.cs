using Basilisque.Base.Auth.Server.Identity;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Relational;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Claims;
using System.Security.Cryptography;

namespace Shoparoon.Server;

internal static class ShoppingLists
{
    internal static void MapShoppingLists(this WebApplication app)
    {
        var api = app.MapGroup("/api/lists").RequireAuthorization();
        _ = api.AddEndpointFilter(async (context, next) =>
        {
            var http = context.HttpContext;
            http.Response.Headers.CacheControl = "no-store";
            if (!HttpMethods.IsGet(http.Request.Method)
                && !await http.RequestServices.GetRequiredService<IAntiforgery>().IsRequestValidAsync(http))
            {
                return Results.BadRequest();
            }

            return await next(context);
        });
        _ = api.MapGet("/", getListsAsync);
        _ = api.MapGet("/catalog", (ShoparoonDbContext database, ClaimsPrincipal principal, CancellationToken token) =>
            ProductCatalog.GetAsync(database, userId(principal), token));
        _ = api.MapPost("/changes", applyAsync);
        _ = api.MapPost("/{id:guid}/members", inviteAsync);
        _ = api.MapPost("/{id:guid}/remove", removeAsync);
        _ = api.MapPost("/accept", acceptAsync);
    }

    private static Guid userId(ClaimsPrincipal principal)
    {
        return Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }

    private static async Task<IResult> getListsAsync(ShoparoonDbContext database, ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var user = userId(principal);
        var lists = await database.Lists.AsNoTracking().Where(l => l.OwnerId == user || (!l.Archived && l.Members.Any(m => m.UserId == user)))
            .Include(l => l.Items).Include(l => l.Members).AsSplitQuery().OrderBy(l => l.Name).ToListAsync(cancellationToken);
        return Results.Ok(lists.Select(l => new
        {
            l.Id,
            l.Name,
            l.Archived,
            l.Grouped,
            l.CategoryOrder,
            Owner = l.OwnerId == user,
            Editable = l.OwnerId == user || l.Members.Any(m => m.UserId == user && m.CanEdit),
            Members = l.OwnerId == user ? l.Members.Select(m => new { m.Email, m.CanEdit, Pending = m.UserId == null }) : null,
            Items = l.Items.OrderBy(i => i.CreatedAt).ThenBy(i => i.Id).Select(i => new
            {
                i.Id,
                i.ListId,
                i.Name,
                i.Amount,
                i.Note,
                i.Category,
                i.Status,
                i.Revision,
                i.CreatedAt,
                i.PurchasedAt,
                i.ProductId,
                i.Icon,
                CheckedByMe = i.CheckedBy == user
            })
        }));
    }

    private static async Task<IResult> applyAsync(Change change, ClaimsPrincipal principal, ShoparoonDbContext database,
        CancellationToken cancellationToken)
    {
        var user = userId(principal);
        if (change.UserId != user || change.Id == Guid.Empty || change.ListId == Guid.Empty)
            return Results.BadRequest();

        await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await database.Changes.AnyAsync(c => c.UserId == user && c.Id == change.Id, cancellationToken))
            return Results.NoContent();

        if (change.Kind == "personal")
        {
            if (change.Items is not [var product] || product == null || !validProduct(product)
                || string.IsNullOrWhiteSpace(product.Icon))
            {
                return Results.BadRequest();
            }

            await ProductCatalog.SaveAsync(database, user, product, cancellationToken);
        }
        else if (change.Kind == "create")
        {
            if (!validName(change.Name))
                return Results.BadRequest();
            _ = database.Lists.Add(new ShoppingList { Id = change.ListId, OwnerId = user, Name = change.Name!.Trim() });
        }
        else
        {
            var list = await database.Lists.Include(l => l.Members).Include(l => l.Items).AsSplitQuery()
                .SingleOrDefaultAsync(l => l.Id == change.ListId, cancellationToken);
            if (list == null || !canEdit(list, user))
                return Results.StatusCode(403);

            if (change.Kind == "settings")
            {
                if (list.OwnerId != user)
                    return Results.StatusCode(403);
                if (!validName(change.Name) || change.CategoryOrder is not { Length: 5 }
                    || !change.CategoryOrder.Order().SequenceEqual("01234"))
                {
                    return Results.BadRequest();
                }

                list.Name = change.Name!.Trim();
                list.Archived = change.Archived;
                list.Grouped = change.Grouped;
                list.CategoryOrder = change.CategoryOrder;
            }
            else
            {
                if (list.Archived || change.Items is not { Length: > 0 } || change.Items.Any(i => i == null || i.Id == Guid.Empty)
                    || change.Items.Select(i => i.Id).Distinct().Count() != change.Items.Length)
                {
                    return Results.BadRequest();
                }

                if (change.Kind == "move")
                {
                    var destination = await database.Lists.Include(l => l.Members)
                        .SingleOrDefaultAsync(l => l.Id == change.DestinationId, cancellationToken);
                    if (destination == null || destination.Archived || destination.Id == list.Id || !canEdit(destination, user))
                        return Results.StatusCode(403);
                }

                foreach (var input in change.Items)
                {
                    if (!applyItem(database, list, change, input))
                        return Results.Conflict();
                    if (input.SavePersonal && change.Kind is "add" or "edit")
                        await ProductCatalog.SaveAsync(database, user, input, cancellationToken);
                }
            }
        }

        _ = database.Changes.Add(new AppliedChange { UserId = user, Id = change.Id });
        try
        {
            _ = await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Results.NoContent();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Results.Conflict();
        }
        catch (DbUpdateException e) when (e.InnerException is Npgsql.PostgresException { SqlState: "23505" or "40001" })
        {
            return Results.Conflict();
        }
        catch (Npgsql.PostgresException e) when (e.SqlState == "40001")
        {
            return Results.Conflict();
        }
    }

    private static bool validName(string? name)
    {
        return !string.IsNullOrWhiteSpace(name) && name.Length <= 80;
    }

    private static bool canEdit(ShoppingList list, Guid user)
    {
        return list.OwnerId == user || list.Members.Any(m => m.UserId == user && m.CanEdit);
    }

    private static bool validProduct(ItemInput input)
    {
        return !string.IsNullOrWhiteSpace(input.Name) && input.Name.Length <= 100
            && input.Category is >= 0 and <= 4 && input.ProductId is not { Length: > 80 }
            && input.Icon is not { Length: > 80 };
    }

    private static bool applyItem(ShoparoonDbContext database, ShoppingList list, Change change, ItemInput input)
    {
        var item = list.Items.SingleOrDefault(x => x.Id == input.Id);
        if (change.Kind is "add" or "edit")
        {
            if (!validProduct(input) || input.Amount is not { Length: <= 40 }
                || input.Note is not { Length: <= 250 }
                || (input.SavePersonal && string.IsNullOrWhiteSpace(input.Icon)))
            {
                return false;
            }

            if (change.Kind == "add")
            {
                if (item != null)
                    return false;
                item = new ShoppingItem { Id = input.Id, ListId = list.Id, Name = input.Name!, CreatedAt = DateTimeOffset.UtcNow };
                _ = database.Items.Add(item);
            }
            else if (item == null || item.Status == "history" || item.Revision != input.Revision)
            {
                return false;
            }

            item.Name = input.Name!.Trim();
            item.Amount = input.Amount.Trim();
            item.Note = input.Note.Trim();
            item.Category = input.Category;
            item.ProductId = input.ProductId;
            item.Icon = input.Icon;
            item.Revision++;
            return true;
        }

        if (item == null || item.Status == "history")
            return false;
        if (change.Kind == "status" && input.Status is "open" or "done" or "next")
        {
            if (item.Status == input.Status)
                return true;
            if (item.Status != input.PreviousStatus || item.Revision != input.Revision)
                return false;
            item.Status = input.Status;
            item.CheckedBy = input.Status == "done" ? change.UserId : null;
        }
        else if (item.Revision != input.Revision)
        {
            return false;
        }
        else if (change.Kind == "delete")
        {
            _ = database.Items.Remove(item);
        }
        else if (change.Kind == "move")
        {
            item.ListId = change.DestinationId;
        }
        else if (change.Kind == "finish" && item.Status is "done" or "next")
        {
            item.PurchasedAt = item.Status == "done" ? DateTimeOffset.UtcNow : null;
            item.Status = item.Status == "done" ? "history" : "open";
        }
        else
        {
            return false;
        }

        item.Revision++;
        return true;
    }

    private static async Task<IResult> inviteAsync(Guid id, MemberInput input, ClaimsPrincipal principal,
        ShoparoonDbContext database, UserManager<LocalUser> users, Invitations mail, CancellationToken cancellationToken)
    {
        if (input.Email is not { Length: > 0 and <= 256 } || !new EmailAddressAttribute().IsValid(input.Email))
            return Results.BadRequest();

        var user = userId(principal);
        var list = await database.Lists.Include(l => l.Members)
            .SingleOrDefaultAsync(l => l.Id == id && l.OwnerId == user && !l.Archived, cancellationToken);
        if (list == null)
            return Results.StatusCode(403);

        var email = input.Email.Trim();
        var recipient = await users.FindByEmailAsync(email);
        if (recipient?.Id == user)
            return Results.BadRequest();

        var member = list.Members.SingleOrDefault(m => string.Equals(m.Email, email, StringComparison.OrdinalIgnoreCase));
        if (member == null)
        {
            member = new ListMember { ListId = id, Email = email };
            list.Members.Add(member);
        }

        member.CanEdit = input.CanEdit;
        if (member.UserId != null)
        {
            _ = await database.SaveChangesAsync(cancellationToken);
            return Results.NoContent();
        }

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        member.InvitationHash = Invitations.Hash(token);
        member.ExpiresAt = DateTimeOffset.UtcNow.AddHours(24);
        _ = await database.SaveChangesAsync(cancellationToken);
        await mail.SendListInvitationAsync(email, list.Name, token, cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> removeAsync(Guid id, MemberInput input, ClaimsPrincipal principal,
        ShoparoonDbContext database, CancellationToken cancellationToken)
    {
        var user = userId(principal);
        if (!await database.Lists.AnyAsync(l => l.Id == id && l.OwnerId == user, cancellationToken))
            return Results.StatusCode(403);
        _ = await database.Members.Where(m => m.ListId == id && m.Email == input.Email
            && database.Lists.Any(l => l.Id == id && l.OwnerId == user)).ExecuteDeleteAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> acceptAsync(AcceptInput input, ClaimsPrincipal principal,
        ShoparoonDbContext database, UserManager<LocalUser> users, CancellationToken cancellationToken)
    {
        if (input.Token is not { Length: 64 })
            return Results.BadRequest();

        var hash = Invitations.Hash(input.Token);
        var member = await database.Members.SingleOrDefaultAsync(m => m.InvitationHash == hash
            && m.ExpiresAt > DateTimeOffset.UtcNow && m.UserId == null, cancellationToken);
        var user = await users.GetUserAsync(principal);
        if (member == null || user is not { EmailConfirmed: true, Enabled: true }
            || !string.Equals(user.Email, member.Email, StringComparison.OrdinalIgnoreCase))
        {
            return Results.StatusCode(403);
        }

        member.UserId = user.Id;
        member.InvitationHash = null;
        member.ExpiresAt = null;
        _ = await database.SaveChangesAsync(cancellationToken);
        return Results.Ok(new { member.ListId });
    }

    internal sealed record Change(Guid Id, Guid UserId, Guid ListId, string Kind, string? Name, bool Archived,
        bool Grouped, string? CategoryOrder, Guid DestinationId, ItemInput[]? Items);
    internal sealed record ItemInput(Guid Id, string? Name, string? Amount, string? Note, int Category,
        string? Status, string? PreviousStatus, int Revision, string? ProductId, string? Icon, bool SavePersonal);
    internal sealed record MemberInput(string Email, bool CanEdit);
    internal sealed record AcceptInput(string Token);
}