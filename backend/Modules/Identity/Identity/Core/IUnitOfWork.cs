using Microsoft.EntityFrameworkCore.Storage;

namespace Identity.Core;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    // Only for a change that UserManager saves on its own and that must succeed or fail together with ours.
    Task<IDbContextTransaction> BeginTransactionAsync();
}
