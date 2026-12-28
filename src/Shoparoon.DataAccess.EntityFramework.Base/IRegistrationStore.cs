using Shoparoon.Core;

namespace Shoparoon.DataAccess.EntityFramework.Base;

public interface IRegistrationStore
{
    Task<RegistrationInvitation?> FindAsync(string tokenHash, CancellationToken cancellationToken);
    Task<RegistrationInvitation?> GetAdministratorAsync(CancellationToken cancellationToken);
    Task SaveAsync(RegistrationInvitation invitation, CancellationToken cancellationToken);
    Task<bool> AcceptAsync(string tokenHash, Guid userId, CancellationToken cancellationToken);
}
