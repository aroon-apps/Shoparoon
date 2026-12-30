namespace Shoparoon.Core;

public sealed class CatalogProduct
{
    public required string Id { get; init; }
    public required string[] English { get; init; }
    public required string[] German { get; init; }
    public required string Icon { get; init; }
    public int Category { get; init; }
}

public sealed class PersonalProduct
{
    public Guid UserId { get; init; }
    public required string Key { get; init; }
    public required string Name { get; set; }
    public string? ProductId { get; set; }
    public required string Icon { get; set; }
    public int Category { get; set; }
}