namespace Shoparoon.Core;

public sealed class ShoppingList
{
    public Guid Id { get; init; }
    public Guid OwnerId { get; init; }
    public required string Name { get; set; }
    public bool Archived { get; set; }
    public bool Grouped { get; set; } = true;
    public string CategoryOrder { get; set; } = "01234";
    public List<ShoppingItem> Items { get; } = [];
    public List<ListMember> Members { get; } = [];
}

public sealed class ShoppingItem
{
    public Guid Id { get; init; }
    public Guid ListId { get; set; }
    public required string Name { get; set; }
    public string Amount { get; set; } = "";
    public string Note { get; set; } = "";
    public int Category { get; set; }
    public string Status { get; set; } = "open";
    public int Revision { get; set; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? PurchasedAt { get; set; }
    public Guid? CheckedBy { get; set; }
    public string? ProductId { get; set; }
    public string? Icon { get; set; }
}

public sealed class ListMember
{
    public Guid ListId { get; init; }
    public required string Email { get; init; }
    public Guid? UserId { get; set; }
    public bool CanEdit { get; set; }
    public string? InvitationHash { get; set; }
    public DateTimeOffset? ExpiresAt { get; set; }
}

public sealed class AppliedChange
{
    public Guid UserId { get; init; }
    public Guid Id { get; init; }
}