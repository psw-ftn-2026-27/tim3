using Games.Domain.Races;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Races;

internal static class RaceConfiguration
{
    public static void ConfigureRaces(this ModelBuilder modelBuilder)
    {
        ConfigureRace(modelBuilder.Entity<Race>());
        ConfigureRaceParticipant(modelBuilder.Entity<RaceParticipant>());
        ConfigureRaceMember(modelBuilder.Entity<RaceMember>());
    }

    private static void ConfigureRace(EntityTypeBuilder<Race> builder)
    {
        builder.Property(race => race.Id).ValueGeneratedNever();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.HasIndex(race => race.LobbyId).IsUnique();

        builder.PrimitiveCollection(race => race.ChallengeIds)
            .HasField("_challengeIds");

        builder.HasMany(race => race.Participants)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(race => race.Participants).AutoInclude();
    }

    private static void ConfigureRaceParticipant(EntityTypeBuilder<RaceParticipant> builder)
    {
        builder.ToTable("RaceParticipants");
        builder.Property(participant => participant.Id).ValueGeneratedNever();

        builder.PrimitiveCollection(participant => participant.SolvedChallengeIds)
            .HasField("_solvedChallengeIds");

        builder.HasMany(participant => participant.Members)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(participant => participant.Members).AutoInclude();
    }

    private static void ConfigureRaceMember(EntityTypeBuilder<RaceMember> builder)
    {
        builder.ToTable("RaceMembers");
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.HasIndex(member => member.ExplorerId);
    }
}
