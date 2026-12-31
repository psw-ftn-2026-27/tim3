using Games.Domain.Chains;
using Games.Domain.Lobbies;
using Shared.Domain.Exceptions;

namespace Games.Domain.Races;

// Racing changes the race, its lobby and the explorers' total experience together, so the rules that span them live
// here. The quiz, location challenge and social challenge call it from their own rules.
public sealed class CompetitionRace
{
    // A challenge is activated either in the race of the given lobby, or outside a race when there is no lobby.
    // Outside a race, the race is the one the explorer is in now, null when there is none.
    public void EnsureCanActivate(ChainMembership? membership, Guid challengeId, Guid? lobbyId, Race? race,
        Guid explorerId, DateTime now)
    {
        if (lobbyId is null)
        {
            EnsureNotFromCompetition(membership);
            if (race?.IsCompeting(explorerId, now) == true)
            {
                throw new DomainException("You are still competing. Finish or leave the competition first.");
            }
            return;
        }

        if (race is null || race.LobbyId != lobbyId)
        {
            throw new DomainException("This challenge can be solved only in its competition.");
        }
        race.EnsureCanSolve(explorerId, challengeId, now);
    }

    public void EnsureCanSolve(ChainMembership? membership, Guid challengeId, CompetitionRun? run, Guid explorerId, DateTime now)
    {
        if (run is null)
        {
            EnsureNotFromCompetition(membership);
            return;
        }

        run.Race.EnsureCanSolve(explorerId, challengeId, now);
    }

    // P2, P6: the place is known as soon as the participant finishes, so the experience is awarded at once.
    public void RecordSolved(Guid challengeId, CompetitionRun? run, Guid explorerId, DateTime now)
    {
        if (run is null)
        {
            return;
        }

        run.Race.RecordSolved(explorerId, challengeId, now);
        var participant = run.Race.ParticipantOf(explorerId)!;
        if (participant.FinishedAt is null)
        {
            return;
        }
        AwardMembers(run, participant);
        // P3: the first to finish starts the timer, and the last one closes the race.
        if (participant.Place == 1 || run.Race.ClosedAt is not null)
        {
            run.Lobby.EndGameAt(run.Race.EndsAt);
        }
    }

    public void Abandon(Race race, Lobby lobby, Guid explorerId, DateTime now)
    {
        race.Abandon(explorerId, now);
        if (race.ClosedAt is not null)
        {
            lobby.EndGameAt(race.EndsAt);
        }
    }

    // P9: the day is a day on the server's local clock, while moments are stored in UTC, as for a social challenge.
    // Returned as UTC bounds, from inclusive to exclusive.
    public static (DateTime From, DateTime To) DayOf(DateTime moment)
    {
        var day = DateOnly.FromDateTime(moment.ToLocalTime());
        return (day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime(),
            day.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Local).ToUniversalTime());
    }

    // P7, P9: every member who has not abandoned the race gets the full amount for the place, unless this
    // competition already rewarded them today.
    private static void AwardMembers(CompetitionRun run, RaceParticipant participant)
    {
        var experienceForPlace = ExperienceForPlace(run.CompetitionExperience, participant.Place!.Value);
        foreach (var member in participant.Members.Where(member => member.AbandonedAt is null))
        {
            var experienceGained = run.RewardedToday.Contains(member.ExplorerId) ? 0 : experienceForPlace;
            run.Race.Award(member.ExplorerId, experienceGained);
            run.MemberExperiences.Single(experience => experience.ExplorerId == member.ExplorerId)
                .AddExperience(experienceGained);
        }
    }

    // P6: 100%, 50% and 25%, rounded down.
    private static int ExperienceForPlace(int competitionExperience, int place)
    {
        return place switch
        {
            1 => competitionExperience,
            2 => competitionExperience / 2,
            3 => competitionExperience / 4,
            _ => 0
        };
    }

    private static void EnsureNotFromCompetition(ChainMembership? membership)
    {
        if (membership?.Kind == ChainKind.Competition)
        {
            throw new DomainException("This challenge can be solved only in its competition.");
        }
    }
}
