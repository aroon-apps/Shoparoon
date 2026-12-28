using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Base;

namespace Shoparoon.DataAccess.EntityFramework.Relational;

public sealed class RegistrationStore(ShoparoonDbContext database, LocalIdentityDbContext identity)
    : IRegistrationStore
{
    public Task<RegistrationInvitation?> FindAsync(string tokenHash, CancellationToken cancellationToken) =>
        database.Invitations.AsNoTracking().SingleOrDefaultAsync(
            x => x.TokenHash == tokenHash && x.AcceptedBy == null && x.ExpiresAt > DateTimeOffset.UtcNow,
            cancellationToken);

    public Task<RegistrationInvitation?> GetAdministratorAsync(CancellationToken cancellationToken) =>
        database.Invitations.SingleOrDefaultAsync(x => x.IsAdministrator, cancellationToken);

    public async Task SaveAsync(RegistrationInvitation invitation, CancellationToken cancellationToken)
    {
        if (database.Entry(invitation).State == EntityState.Detached)
            database.Invitations.Add(invitation);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AcceptAsync(string tokenHash, Guid userId, CancellationToken cancellationToken)
    {
        // Account creation and invitation redemption must commit together.
        var transaction = identity.Database.CurrentTransaction
            ?? throw new InvalidOperationException("An account transaction is required.");
        database.Database.SetDbConnection(identity.Database.GetDbConnection());
        await database.Database.UseTransactionAsync(transaction.GetDbTransaction(), cancellationToken);
        var updated = await database.Invitations
            .Where(x => x.TokenHash == tokenHash && x.AcceptedBy == null && x.ExpiresAt > DateTimeOffset.UtcNow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.AcceptedBy, userId), cancellationToken);
        return updated == 1;
    }
}
