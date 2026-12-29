using Identity.Core.Sessions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Identity.Infrastructure.Sessions;

internal static class SessionConfiguration
{
    public static void ConfigureSessions(this ModelBuilder modelBuilder)
    {
        ConfigureSession(modelBuilder.Entity<Session>());
        ConfigureToken(modelBuilder.Entity<RefreshToken>());
    }

    // No row version: two tabs may refresh the same session at once, and both must succeed (P4).
    private static void ConfigureSession(EntityTypeBuilder<Session> builder)
    {
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.EndReason).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(session => session.UserId);

        builder.HasMany(session => session.Tokens)
            .WithOne()
            .HasForeignKey("SessionId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(session => session.Tokens).UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static void ConfigureToken(EntityTypeBuilder<RefreshToken> builder)
    {
        builder.ToTable("RefreshTokens");
        builder.Property(token => token.Id).ValueGeneratedNever();
        builder.Property(token => token.Hash).HasMaxLength(64);
        builder.HasIndex(token => token.Hash).IsUnique();
    }
}
