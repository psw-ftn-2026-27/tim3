using Games.Domain.Competitions;
using Games.Domain.Races;

namespace Games.Application.CompetitionRacing;

// A race as the asking explorer sees it. SecondsLeft is the time to its end, which is the timer once somebody has
// finished, and null when the race is closed. ExperienceGained is null until the explorer or their team finishes,
// and for one who abandoned the race. Participants are ordered by place, then by the number of solved challenges.
public sealed record RaceDto(
    Guid LobbyId,
    string CompetitionName,
    CompetitionType CompetitionType,
    RaceState State,
    int? SecondsLeft,
    bool IsCompeting,
    int? ExperienceGained,
    List<RaceChallengeDto> Challenges,
    List<RaceParticipantDto> Participants);
