using Identity.Core;
using Identity.Core.Sessions;
using Identity.Infrastructure.Sessions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Identity.Infrastructure;

internal sealed class IdentityModuleDbContext
    : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>, IUnitOfWork
{
    public IdentityModuleDbContext(DbContextOptions<IdentityModuleDbContext> options) : base(options) { }

    public DbSet<Session> Sessions => Set<Session>();

    public Task<IDbContextTransaction> BeginTransactionAsync()
    {
        return Database.BeginTransactionAsync();
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("identity");
        builder.ConfigureSessions();
    }
}
