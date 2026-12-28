namespace Shoparoon.Core;

public sealed class RegistrationInvitation
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required string Email { get; init; }
    public required string TokenHash { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public bool IsAdministrator { get; init; }
    public Guid? AcceptedBy { get; set; }
}
