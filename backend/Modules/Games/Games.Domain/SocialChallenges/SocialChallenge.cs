using Games.Domain.Locations;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.SocialChallenges;

public sealed class SocialChallenge : AggregateRoot
{
    public string Name { get; private set; }
    public SocialChallengeStatus Status { get; private set; }
    public ActivePeriod ActivePeriod { get; private set; }
    public Gathering Gathering { get; private set; }
    public Completion Completion { get; private set; }
    public Location? Location { get; private set; }
    public Guid? ThematicChallengeId { get; private set; }

    private SocialChallenge()
    {
        Name = null!;
        ActivePeriod = null!;
        Gathering = null!;
        Completion = null!;
    }

    public SocialChallenge(string name, ActivePeriod activePeriod, Gathering gathering, Completion completion,
        Location? location, Guid? thematicChallengeId = null)
        : base(Guid.NewGuid())
    {
        EnsureValidName(name);

        Name = name;
        Status = SocialChallengeStatus.Draft;
        ActivePeriod = activePeriod;
        Gathering = gathering;
        Completion = completion;
        Location = location;
        ThematicChallengeId = thematicChallengeId;
    }

    public void Update(string name, ActivePeriod activePeriod, Gathering gathering, Completion completion,
        Location? location)
    {
        if (Status != SocialChallengeStatus.Draft)
        {
            throw new DomainException("A social challenge can be changed only while it is a draft.");
        }
        EnsureValidName(name);

        Name = name;
        ActivePeriod = activePeriod;
        Gathering = gathering;
        Completion = completion;
        Location = location;
    }

    public void Publish()
    {
        EnsurePublishable("A social challenge");

        TransitionTo(SocialChallengeStatus.Published,
            "Only a draft social challenge can be published.",
            SocialChallengeStatus.Draft);
    }

    // P4 of thematic challenge publication: a social challenge in the chain is published with its thematic challenge,
    // under the same conditions as Publish. Only ThematicChallengePublishing calls it, so the messages name the challenge.
    public void PublishWithThematicChallenge()
    {
        var subject = $"The social challenge \"{Name}\" in the chain";
        EnsurePublishable(subject);

        ChangeStatus(SocialChallengeStatus.Published,
            $"{subject} can be published only as a draft.",
            SocialChallengeStatus.Draft);
    }

    public void Retire() => TransitionTo(SocialChallengeStatus.Retired,
        "Only a published social challenge can be retired.",
        SocialChallengeStatus.Published);

    public void Reactivate() => TransitionTo(SocialChallengeStatus.Published,
        "Only a retired social challenge can be reactivated.",
        SocialChallengeStatus.Retired);

    public void Archive() => TransitionTo(SocialChallengeStatus.Archived,
        "Only a published or retired social challenge can be archived.",
        SocialChallengeStatus.Published, SocialChallengeStatus.Retired);

    public void EnsureDeletable()
    {
        if (Status != SocialChallengeStatus.Draft && Status != SocialChallengeStatus.Archived)
        {
            throw new DomainException("Only a draft or archived social challenge can be deleted.");
        }
    }

    private void EnsurePublishable(string subject)
    {
        if (Location is null)
        {
            throw new DomainException($"{subject} requires a location to be published.");
        }
    }

    private void TransitionTo(SocialChallengeStatus target, string errorMessage,
        params SocialChallengeStatus[] allowedFrom)
    {
        // A social challenge in a thematic challenge's chain follows that thematic challenge and has no lifecycle of its own.
        if (ThematicChallengeId is not null)
        {
            throw new DomainException("A social challenge in a thematic challenge changes its status only together with the thematic challenge.");
        }

        ChangeStatus(target, errorMessage, allowedFrom);
    }

    private void ChangeStatus(SocialChallengeStatus target, string errorMessage,
        params SocialChallengeStatus[] allowedFrom)
    {
        if (!allowedFrom.Contains(Status))
        {
            throw new DomainException(errorMessage);
        }

        Status = target;
    }

    private static void EnsureValidName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A social challenge requires a name.");
        }
    }
}
