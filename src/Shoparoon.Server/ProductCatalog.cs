using Microsoft.EntityFrameworkCore;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Relational;
using System.Text.Json;

namespace Shoparoon.Server;

internal static class ProductCatalog
{
    internal static async Task SeedAsync(ShoparoonDbContext database)
    {
        using var stream = typeof(ProductCatalog).Assembly.GetManifestResourceStream("Shoparoon.Server.catalog.json")!;
        var products = await JsonSerializer.DeserializeAsync<CatalogProduct[]>(stream, JsonSerializerOptions.Web)
            ?? throw new InvalidOperationException("The product catalog is empty.");
        var ids = await database.Catalog.Select(x => x.Id).ToListAsync();
        database.Catalog.AddRange(products.Where(x => !ids.Contains(x.Id)));
        _ = await database.SaveChangesAsync();
    }

    internal static async Task<IResult> GetAsync(ShoparoonDbContext database, Guid user, CancellationToken cancellationToken)
    {
        var products = await database.Catalog.AsNoTracking().OrderBy(x => x.Id).ToListAsync(cancellationToken);
        var preferences = await database.PersonalProducts.AsNoTracking().Where(x => x.UserId == user)
            .Select(x => new { x.Name, x.ProductId, x.Icon, x.Category }).ToListAsync(cancellationToken);
        var purchases = await database.Items.AsNoTracking()
            .Where(x => x.CheckedBy == user && x.Status == "history")
            .OrderByDescending(x => x.PurchasedAt).ThenByDescending(x => x.Id)
            .Select(x => new { x.Name, x.ProductId, x.Icon, x.Category, x.Amount, x.PurchasedAt })
            .ToListAsync(cancellationToken);

        return Results.Ok(new { products, preferences, purchases = purchases.DistinctBy(x => x.Name, StringComparer.OrdinalIgnoreCase) });
    }

    internal static async Task SaveAsync(ShoparoonDbContext database, Guid user, ShoppingLists.ItemInput input,
        CancellationToken cancellationToken)
    {
        var name = input.Name!.Trim();
        var key = name.ToUpperInvariant();
        var entry = await database.PersonalProducts.FindAsync([user, key], cancellationToken);
        if (entry == null)
        {
            entry = new PersonalProduct { UserId = user, Key = key, Name = name, Icon = input.Icon! };
            _ = database.PersonalProducts.Add(entry);
        }
        entry.Name = name;
        entry.ProductId = input.ProductId;
        entry.Icon = input.Icon!;
        entry.Category = input.Category;
    }
}