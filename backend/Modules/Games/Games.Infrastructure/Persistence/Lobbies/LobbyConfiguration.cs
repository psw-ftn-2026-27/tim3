using Games.Domain.Lobbies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.Lobbies;

internal static class LobbyConfiguration
{
    public static void ConfigureLobbies(this ModelBuilder modelBuilder)
    {
        ConfigureLobby(modelBuilder.Entity<Lobby>());
        ConfigureLobbyMember(modelBuilder.Entity<LobbyMember>());
        ConfigureLobbyTeam(modelBuilder.Entity<LobbyTeam>());
    }

    private static void ConfigureLobby(EntityTypeBuilder<Lobby> builder)
    {
        builder.Property(lobby => lobby.Id).ValueGeneratedNever();
        builder.Property<long>("_revision").HasColumnName("Revision").IsConcurrencyToken();
        builder.HasIndex(lobby => new { lobby.CompetitionId, lobby.Number }).IsUnique();
        builder.HasIndex(lobby => new { lobby.OpenedBy, lobby.OpenedAt });

        builder.OwnsOne(lobby => lobby.Limits, limits =>
        {
            limits.Property(value => value.MaxParticipants).HasColumnName("MaxParticipants");
            limits.Property(value => value.MaxTeamSize).HasColumnName("MaxTeamSize");
        });

        builder.HasMany(lobby => lobby.Members)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(lobby => lobby.Teams)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(lobby => lobby.Members).AutoInclude();
        builder.Navigation(lobby => lobby.Teams).AutoInclude();
    }

    private static void ConfigureLobbyMember(EntityTypeBuilder<LobbyMember> builder)
    {
        builder.ToTable("LobbyMembers");
        builder.Property(member => member.Id).ValueGeneratedNever();
        builder.HasIndex(member => new { member.ExplorerId, member.JoinNumber }).IsUnique();
    }

    private static void ConfigureLobbyTeam(EntityTypeBuilder<LobbyTeam> builder)
    {
        builder.ToTable("LobbyTeams");
        builder.Property(team => team.Id).ValueGeneratedNever();
        builder.Property(team => team.Name).HasMaxLength(LobbyTeam.MaxNameLength);
    }
}
