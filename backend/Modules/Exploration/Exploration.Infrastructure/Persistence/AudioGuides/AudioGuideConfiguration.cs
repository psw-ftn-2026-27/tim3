using Exploration.Domain.AudioGuides;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.AudioGuides;

internal static class AudioGuideConfiguration
{
    public static void ConfigureAudioGuides(this ModelBuilder modelBuilder)
    {
        ConfigureAudioGuide(modelBuilder.Entity<AudioGuide>());
    }

    private static void ConfigureAudioGuide(EntityTypeBuilder<AudioGuide> builder)
    {
        // A tour has at most one audio guide, even when two first recordings arrive at the same time.
        builder.HasIndex(audioGuide => audioGuide.TourId).IsUnique();

        builder.OwnsMany(audioGuide => audioGuide.Recordings, recordings =>
        {
            recordings.ToJson();
        });
    }
}
