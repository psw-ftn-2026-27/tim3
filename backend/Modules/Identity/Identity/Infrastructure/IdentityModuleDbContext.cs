using Identity.Core;
using Identity.Core.BanHistories;
using Identity.Core.Sessions;
using Identity.Infrastructure.BanHistories;
using Identity.Infrastructure.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Npgsql;
using Shared.Domain.Exceptions;

namespace Identity.Infrastructure;

internal sealed class IdentityModuleDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IUnitOfWork
{
    private const string ConcurrentDecisionMessage = "The account changed. Refresh and try again.";

    public IdentityModuleDbContext(DbContextOptions<IdentityModuleDbContext> options) : base(options) { }

    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<BanHistory> BanHistories => Set<BanHistory>();

    public Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return Database.BeginTransactionAsync();
    }

    // Two administrators can decide about the same user at once; the later one is rejected.
    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException exception) when (exception.Entries.Any(entry => entry.Entity is BanHistory))
        {
            throw new DomainException(ConcurrentDecisionMessage);
        }
        catch (DbUpdateException exception) when (IsDuplicateBanHistory(exception))
        {
            throw new DomainException(ConcurrentDecisionMessage);
        }
    }

    private static bool IsDuplicateBanHistory(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            SchemaName: "identity",
            ConstraintName: "IX_BanHistories_UserId"
        };
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("identity");
        builder.ConfigureSessions();
        builder.ConfigureBanHistories();
    }
}
