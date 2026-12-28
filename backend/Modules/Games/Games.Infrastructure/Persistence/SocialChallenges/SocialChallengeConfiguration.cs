using Games.Domain.SocialChallenges;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.SocialChallenges;

internal static class SocialChallengeConfiguration
{
    public static void ConfigureSocialChallenges(this ModelBuilder modelBuilder)
    {
        ConfigureSocialChallenge(modelBuilder.Entity<SocialChallenge>());
    }

    private static void ConfigureSocialChallenge(EntityTypeBuilder<SocialChallenge> builder)
    {
        builder.Property(socialChallenge => socialChallenge.Name).HasMaxLength(200);
        builder.Property(socialChallenge => socialChallenge.Status).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(socialChallenge => socialChallenge.ActivePeriod);

        // The gathering and the completion keep the columns they had before they were grouped into value objects.
        builder.OwnsOne(socialChallenge => socialChallenge.Gathering, gathering =>
        {
            gathering.Property(value => value.PeopleRequired).HasColumnName("PeopleRequired");
            gathering.Property(value => value.Radius).HasColumnName("GatheringRadius");
        });
        builder.OwnsOne(socialChallenge => socialChallenge.Completion, completion =>
        {
            completion.Property(value => value.ExperienceGained).HasColumnName("ExperienceGained");
            completion.Property(value => value.EndMessage).HasColumnName("EndMessage");
        });
        builder.OwnsOne(socialChallenge => socialChallenge.Location);
        builder.OwnsOne(socialChallenge => socialChallenge.ChainMembership, membership =>
        {
            membership.Property(value => value.Kind).HasConversion<string>().HasMaxLength(20);
        });
    }
}
