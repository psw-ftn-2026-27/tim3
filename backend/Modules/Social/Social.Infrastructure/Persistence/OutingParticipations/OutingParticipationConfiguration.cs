using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Social.Domain.OutingParticipations;

namespace Social.Infrastructure.Persistence.OutingParticipations;

internal static class OutingParticipationConfiguration
{
    public static void ConfigureOutingParticipations(this ModelBuilder modelBuilder)
    {
        ConfigureOutingParticipation(modelBuilder.Entity<OutingParticipation>());
    }

    private static void ConfigureOutingParticipation(EntityTypeBuilder<OutingParticipation> builder)
    {
        // A member has at most one participation in an outing, even when two requests arrive at the same time.
        builder.HasIndex(participation => new { participation.OutingId, participation.MemberId }).IsUnique();

        builder.OwnsMany(participation => participation.Progress, progress =>
        {
            progress.ToJson();
        });
    }
}
