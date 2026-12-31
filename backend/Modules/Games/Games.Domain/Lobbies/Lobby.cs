using Games.Domain.Competitions;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.Lobbies;

// Where explorers gather for one game of a competition. The competition itself is referred to by ID only,
// and its limits are copied, because a published competition no longer changes.
public sealed class Lobby : AggregateRoot
{
    public static readonly TimeSpan StartDeadline = TimeSpan.FromMinutes(90);
    public static readonly TimeSpan CountdownDuration = TimeSpan.FromSeconds(30);
    private const int MinParticipantsToStart = 2;

    private readonly List<LobbyMember> _members = [];
    private readonly List<LobbyTeam> _teams = [];
    // Grows with every change of the lobby, its members or its teams, so of two changes made
    // at the same time the later one is refused.
    private long _revision;

    public Guid CompetitionId { get; private set; }
    // P2: the ordinal of the lobby within its competition. Two lobbies opened at the same time get
    // the same one, and the database keeps only the first.
    public int Number { get; private set; }
    public Guid OpenedBy { get; private set; }
    public DateTime OpenedAt { get; private set; }
    public Guid HostId { get; private set; }
    public DateTime? CountdownStartedAt { get; private set; }
    // Set only when an action closes the lobby. One closed by the passing of time is recognised by StateAt.
    public DateTime? ClosedAt { get; private set; }
    // The end of the game, null until the race decides it. Before that, the longest duration applies.
    public DateTime? GameEndsAt { get; private set; }
    public ParticipantLimits Limits { get; private set; }
    public int? MinTeamSize { get; private set; }
    public TimeSpan MaxDuration { get; private set; }
    public IReadOnlyList<LobbyMember> Members => _members;
    public IReadOnlyList<LobbyTeam> Teams => _teams;

    public DateTime? GameStartsAt => CountdownStartedAt + CountdownDuration;

    private bool IsForTeams => Limits.MaxTeamSize is not null;

    private Lobby()
    {
        Limits = null!;
    }

    // P9: the lobby starts empty, hosted by the explorer who opened it.
    // The smallest team size is null for an individual competition.
    public Lobby(Guid competitionId, int number, Guid openedBy, ParticipantLimits limits, int? minTeamSize, TimeSpan maxDuration,
        DateTime openedAt) : base(Guid.NewGuid())
    {
        CompetitionId = competitionId;
        Number = number;
        OpenedBy = openedBy;
        OpenedAt = openedAt;
        HostId = openedBy;
        // A copy, because the competition stores its own limits.
        Limits = limits with { };
        MinTeamSize = minTeamSize;
        MaxDuration = maxDuration;
    }

    // P10, P11: nobody writes the end of a deadline to the database, so the state is derived from the time.
    // A game whose end the race has not decided counts as over when its longest duration passes, so it never
    // blocks a new lobby for good.
    public LobbyState StateAt(DateTime now)
    {
        if (ClosedAt is not null)
        {
            return LobbyState.Closed;
        }
        if (GameStartsAt is null)
        {
            return now < OpenedAt + StartDeadline ? LobbyState.Waiting : LobbyState.Closed;
        }

        if (now < GameStartsAt)
        {
            return LobbyState.Countdown;
        }
        return now < (GameEndsAt ?? GameStartsAt + MaxDuration) ? LobbyState.Playing : LobbyState.Closed;
    }

    // Whether the countdown ran out in this lobby, also after its game is over.
    public bool HasGameBegunAt(DateTime now) => ClosedAt is null && now >= GameStartsAt;

    // The time left to start a waiting lobby, or to the beginning of the game during the countdown; null afterwards.
    public TimeSpan? TimeLeftAt(DateTime now)
    {
        return StateAt(now) switch
        {
            LobbyState.Waiting => OpenedAt + StartDeadline - now,
            LobbyState.Countdown => GameStartsAt - now,
            _ => null
        };
    }

    // P14: whether the explorer has to stay with this lobby. One left without a team when the game
    // begins does not take part, so they are free to join another lobby.
    public bool Occupies(Guid explorerId, DateTime now)
    {
        return StateAt(now) switch
        {
            LobbyState.Closed => false,
            LobbyState.Playing => _members.Any(member => member.ExplorerId == explorerId && (!IsForTeams || member.TeamId is not null)),
            _ => IsMember(explorerId)
        };
    }

    // The number the explorer joined this lobby with, 0 when they are not in it.
    public int JoinNumberOf(Guid explorerId) =>
        _members.FirstOrDefault(member => member.ExplorerId == explorerId)?.JoinNumber ?? 0;

    // An explorer already in the lobby is not added again. One who joins during the countdown
    // is placed in a team at once, like those who were without one when it started.
    public void Join(Guid explorerId, int joinNumber, DateTime now)
    {
        EnsureGameNotStarted(now);
        if (IsMember(explorerId))
        {
            return;
        }
        EnsureHasRoom();

        _members.Add(new LobbyMember(explorerId, joinNumber, now));
        if (CountdownStartedAt is not null)
        {
            PlaceInTeams();
        }
        ApplyStartConditions();
        _revision++;
    }

    public void Leave(Guid explorerId, DateTime now)
    {
        EnsureGameNotStarted(now);
        var member = GetMember(explorerId);

        _members.Remove(member);
        _revision++;
        RemoveTeamIfEmpty(member.TeamId);
        if (_members.Count == 0)
        {
            ClosedAt = now;
            return;
        }
        if (HostId == explorerId)
        {
            HandHostingToFirstJoined();
        }
        ApplyStartConditions();
    }

    // Making a team also enters it, so its maker leaves the previous team.
    public LobbyTeam CreateTeam(Guid explorerId, string name, DateTime now)
    {
        EnsureGameNotStarted(now);
        EnsureForTeams();
        var member = GetMember(explorerId);
        EnsureHasRoomForTeamOf(member);

        var team = new LobbyTeam(name, explorerId);
        EnsureNameIsFree(name, team.Id);
        _teams.Add(team);
        MoveToTeam(member, team);
        _revision++;
        return team;
    }

    public void JoinTeam(Guid explorerId, Guid teamId, DateTime now)
    {
        EnsureGameNotStarted(now);
        EnsureForTeams();
        var member = GetMember(explorerId);
        var team = GetTeam(teamId);
        if (member.TeamId == teamId)
        {
            return;
        }
        // P6
        if (CountMembersOf(team) >= Limits.MaxTeamSize)
        {
            throw new DomainException("This team is full.");
        }

        MoveToTeam(member, team);
        _revision++;
    }

    public void LeaveTeam(Guid explorerId, DateTime now)
    {
        EnsureGameNotStarted(now);
        EnsureForTeams();
        var member = GetMember(explorerId);
        if (member.TeamId is null)
        {
            throw new DomainException("You are not in a team.");
        }

        var previousTeamId = member.TeamId;
        member.LeaveTeam();
        RemoveTeamIfEmpty(previousTeamId);
        ApplyStartConditions();
        _revision++;
    }

    // P12: the maker renames the team only while in it and before the game begins.
    public void RenameTeam(Guid explorerId, Guid teamId, string name, DateTime now)
    {
        EnsureGameNotStarted(now);
        var team = GetTeam(teamId);
        if (GetMember(explorerId).TeamId != teamId)
        {
            throw new DomainException("You are not in this team.");
        }

        EnsureNameIsFree(name, teamId);
        team.Rename(name, explorerId);
        _revision++;
    }

    // P7, P8, P11: starting only begins the countdown; the game begins when it runs out.
    // P14: players without a team are placed first, because they can complete a team.
    public void Start(Guid explorerId, DateTime now)
    {
        EnsureGameNotStarted(now);
        if (CountdownStartedAt is not null)
        {
            throw new DomainException("The countdown has already started.");
        }
        GetMember(explorerId);
        if (HostId != explorerId)
        {
            throw new DomainException("Only the host of the lobby can start the competition.");
        }
        if (!HasEnoughParticipants())
        {
            throw new DomainException($"At least {MinParticipantsToStart} {(IsForTeams ? "teams" : "players")} are required to start.");
        }
        PlaceInTeams();
        if (!AreTeamsComplete())
        {
            throw new DomainException($"Every team needs at least {MinTeamSize} members to start.");
        }

        CountdownStartedAt = now;
        _revision++;
    }

    // P10: only the explorer who opened the lobby closes it, and only while nobody is in it.
    public void Close(Guid explorerId, DateTime now)
    {
        EnsureGameNotStarted(now);
        if (OpenedBy != explorerId)
        {
            throw new DomainException("Only the explorer who opened the lobby can close it.");
        }
        if (_members.Count > 0)
        {
            throw new DomainException("A lobby can be closed only while nobody is in it.");
        }

        ClosedAt = now;
        _revision++;
    }

    // P13: a game that has begun is played to its end, and a closed lobby stays as it is.
    public void CloseUnstarted(DateTime now)
    {
        if (StateAt(now) is LobbyState.Waiting or LobbyState.Countdown)
        {
            ClosedAt = now;
            _revision++;
        }
    }

    // The end comes from the race, set by CompetitionRace: the timer once the first participant finishes, and
    // the moment nobody competes any more.
    public void EndGameAt(DateTime endsAt)
    {
        if (GameStartsAt is null || ClosedAt is not null || endsAt < GameStartsAt)
        {
            throw new DomainException("Only a game that has begun can end.");
        }

        GameEndsAt = endsAt;
        _revision++;
    }

    // P9, P11: called after every change of members or teams. Conditions that no longer hold stop the countdown;
    // when they hold, a host who has not joined hands the hosting over.
    private void ApplyStartConditions()
    {
        if (!HasEnoughParticipants() || !AreTeamsComplete())
        {
            CountdownStartedAt = null;
            return;
        }
        if (!IsMember(HostId))
        {
            HandHostingToFirstJoined();
        }
    }

    private bool HasEnoughParticipants() =>
        (IsForTeams ? _teams.Count : _members.Count) >= MinParticipantsToStart;

    private bool AreTeamsComplete() => _teams.All(team => CountMembersOf(team) >= MinTeamSize);

    private void HandHostingToFirstJoined()
    {
        HostId = _members.MinBy(member => member.JoinedAt)!.ExplorerId;
    }

    private void MoveToTeam(LobbyMember member, LobbyTeam team)
    {
        var previousTeamId = member.TeamId;
        member.EnterTeam(team.Id);
        RemoveTeamIfEmpty(previousTeamId);
        ApplyStartConditions();
    }

    // P14: whoever has no team enters the smallest one, in the order of joining the lobby.
    // Those left when every team is full stay without one.
    private void PlaceInTeams()
    {
        foreach (var member in _members.Where(member => member.TeamId is null).OrderBy(member => member.JoinedAt))
        {
            var smallestTeam = _teams.MinBy(CountMembersOf);
            if (smallestTeam is null || CountMembersOf(smallestTeam) >= Limits.MaxTeamSize)
            {
                return;
            }
            member.EnterTeam(smallestTeam.Id);
        }
    }

    private void RemoveTeamIfEmpty(Guid? teamId)
    {
        _teams.RemoveAll(team => team.Id == teamId && CountMembersOf(team) == 0);
    }

    // P4: a team competition has room for as many players as its largest number of full teams holds,
    // so newcomers can still fill incomplete teams once every team is made.
    private void EnsureHasRoom()
    {
        var maxPlayers = Limits.MaxParticipants * (Limits.MaxTeamSize ?? 1);
        if (_members.Count >= maxPlayers)
        {
            throw new DomainException("This lobby is full.");
        }
    }

    // P4: the team its maker leaves empty disappears, so it does not count towards the limit.
    private void EnsureHasRoomForTeamOf(LobbyMember maker)
    {
        var remainingTeams = _teams.Count(team => team.Id != maker.TeamId || CountMembersOf(team) > 1);
        if (remainingTeams >= Limits.MaxParticipants)
        {
            throw new DomainException("This lobby already has the largest number of teams.");
        }
    }

    // P12: names that differ only in case or in the spaces around them look the same to the players.
    private void EnsureNameIsFree(string name, Guid teamId)
    {
        if (_teams.Any(team => team.Id != teamId
            && string.Equals(team.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)))
        {
            throw new DomainException($"A team named {name.Trim()} already exists in this lobby.");
        }
    }

    // P4, P5: members and teams change only until the game begins.
    private void EnsureGameNotStarted(DateTime now)
    {
        var state = StateAt(now);
        if (state == LobbyState.Playing)
        {
            throw new DomainException("The game has already started.");
        }
        if (state == LobbyState.Closed)
        {
            throw new DomainException("This lobby is closed.");
        }
    }

    private void EnsureForTeams()
    {
        if (!IsForTeams)
        {
            throw new DomainException("An individual competition has no teams.");
        }
    }

    private int CountMembersOf(LobbyTeam team) => _members.Count(member => member.TeamId == team.Id);

    private bool IsMember(Guid explorerId) => _members.Any(member => member.ExplorerId == explorerId);

    private LobbyMember GetMember(Guid explorerId)
    {
        return _members.FirstOrDefault(member => member.ExplorerId == explorerId)
            ?? throw new DomainException("You are not in this lobby.");
    }

    private LobbyTeam GetTeam(Guid teamId)
    {
        return _teams.FirstOrDefault(team => team.Id == teamId)
            ?? throw new NotFoundException($"Team {teamId} does not exist in this lobby.");
    }
}
