using Basilisque.Base.Auth.DataAccess.EntityFramework.Relational.Model;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Shoparoon.Core;
using Shoparoon.DataAccess.EntityFramework.Base;

namespace Shoparoon.DataAccess.EntityFramework.Relational;

public sealed class RegistrationStore : IRegistrationStore
{
    private readonly ShoparoonDbContext _database;
    private readonly LocalIdentityDbContext _identity;

    public RegistrationStore(ShoparoonDbContext database, LocalIdentityDbContext identity)
    {
        _database = database;
        _identity = identity;
    }

    public Task<RegistrationInvitation?> FindAsync(string tokenHash, CancellationToken cancellationToken)
    {
        return _database.Invitations.AsNoTracking().SingleOrDefaultAsync(
            x => x.TokenHash == tokenHash && x.AcceptedBy == null && x.ExpiresAt > DateTimeOffset.UtcNow,
            cancellationToken);
    }

    public Task<RegistrationInvitation?> GetAdministratorAsync(CancellationToken cancellationToken)
    {
        return _database.Invitations.SingleOrDefaultAsync(x => x.IsAdministrator, cancellationToken);
    }

    public async Task SaveAsync(RegistrationInvitation invitation, CancellationToken cancellationToken)
    {
        if (_database.Entry(invitation).State == EntityState.Detached)
            _ = _database.Invitations.Add(invitation);
        _ = await _database.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> AcceptAsync(string tokenHash, Guid userId, CancellationToken cancellationToken)
    {
        // Account creation and invitation redemption must commit together.
        var transaction = _identity.Database.CurrentTransaction
            ?? throw new InvalidOperationException("An account transaction is required.");
        _database.Database.SetDbConnection(_identity.Database.GetDbConnection());
        _ = await _database.Database.UseTransactionAsync(transaction.GetDbTransaction(), cancellationToken);
        var updated = await _database.Invitations
            .Where(x => x.TokenHash == tokenHash && x.AcceptedBy == null && x.ExpiresAt > DateTimeOffset.UtcNow)
            .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.AcceptedBy, userId), cancellationToken);
        return updated == 1;
    }
}