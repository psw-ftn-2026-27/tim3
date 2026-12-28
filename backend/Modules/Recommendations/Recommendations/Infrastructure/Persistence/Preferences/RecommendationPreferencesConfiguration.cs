using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Recommendations.Core.Preferences;

namespace Recommendations.Infrastructure.Persistence.Preferences;

internal static class RecommendationPreferencesConfiguration
{
    public static void ConfigureRecommendationPreferences(this ModelBuilder modelBuilder)
    {
        ConfigureRecommendationPreferences(modelBuilder.Entity<RecommendationPreferences>());
    }

    private static void ConfigureRecommendationPreferences(EntityTypeBuilder<RecommendationPreferences> builder)
    {
        builder.Property(preferences => preferences.Id).ValueGeneratedNever();
        // One record per user.
        builder.HasIndex(preferences => preferences.UserId).IsUnique();

        // The aggregate exposes only a read-only view, so EF reads and writes the private list.
        builder.Ignore(preferences => preferences.DismissedUserIds);
        builder.PrimitiveCollection<List<Guid>>("_dismissedUserIds")
            .HasColumnName("DismissedUserIds")
            .HasDefaultValueSql("'{}'::uuid[]");
    }
}
