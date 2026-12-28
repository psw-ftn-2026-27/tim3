using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.Profiles;

namespace Social.Infrastructure.Persistence.Profiles;

internal static class ProfileConfiguration
{
    public static void ConfigureProfiles(this ModelBuilder modelBuilder)
    {
        ConfigureProfile(modelBuilder.Entity<Profile>());
        ConfigureFollowRequest(modelBuilder.Entity<FollowRequest>());
    }

    private static void ConfigureProfile(EntityTypeBuilder<Profile> builder)
    {
        builder.HasIndex(profile => profile.UserId).IsUnique();

        builder.HasMany(profile => profile.SentRequests)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(profile => profile.SentRequests).AutoInclude();

        // The bio and the status are values the profile holds, each in its own columns. Profiles that
        // existed before these were added get an empty text and the public level, so the migration
        // succeeds on existing rows; the level is written always, because EF would otherwise skip
        // Everyone (the enum's first value) and an edit could not return a segment to public.
        builder.OwnsOne(profile => profile.Bio, bio =>
        {
            bio.Property(value => value.Text).HasColumnName("Bio").HasMaxLength(Bio.MaxLength)
                .HasDefaultValueSql("''");
            bio.Property(value => value.Visibility).HasColumnName("BioVisibility").HasConversion<string>()
                .HasMaxLength(20).HasDefaultValueSql("'Everyone'").ValueGeneratedNever();
        });
        builder.Navigation(profile => profile.Bio).IsRequired();

        builder.OwnsOne(profile => profile.ReadinessStatus, status =>
        {
            status.Property(value => value.Text).HasColumnName("ReadinessStatus").HasMaxLength(ReadinessStatus.MaxLength)
                .HasDefaultValueSql("''");
            status.Property(value => value.Visibility).HasColumnName("ReadinessStatusVisibility").HasConversion<string>()
                .HasMaxLength(20).HasDefaultValueSql("'Everyone'").ValueGeneratedNever();
        });
        builder.Navigation(profile => profile.ReadinessStatus).IsRequired();

        // The earned segments carry only a visibility level, mapped as strings like the value objects'
        // levels above: NOT NULL with an "Everyone" default so the migration succeeds on existing rows,
        // and written always so an edit can return a segment to public.
        builder.Property(profile => profile.CompletedToursVisibility).HasConversion<string>()
            .HasMaxLength(20).HasDefaultValueSql("'Everyone'").ValueGeneratedNever();
        builder.Property(profile => profile.AchievementsVisibility).HasConversion<string>()
            .HasMaxLength(20).HasDefaultValueSql("'Everyone'").ValueGeneratedNever();
    }

    private static void ConfigureFollowRequest(EntityTypeBuilder<FollowRequest> builder)
    {
        builder.ToTable("FollowRequests");
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.Status).HasConversion<string>().HasMaxLength(20);
    }
}
