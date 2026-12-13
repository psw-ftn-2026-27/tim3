using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.ThematicChallenges;

// Publishing a thematic challenge needs the thematic challenge, every challenge in its chain and the last
// published thematic challenge of the same kind, so the rules that span them live here.
public sealed class ThematicChallengePublishing
{
    public const int MinChainLength = 2;

    // P1 (in ThematicChallenge.Publish), P2, P3, P4: the thematic challenge and its chain are published together,
    // and the first chained challenge that cannot be published stops the publication with a message naming it.
    // The previous one is the last published thematic challenge of the same kind, if any.
    // A location challenge has no status, so it becomes available through the published thematic challenge alone.
    public void Publish(ThematicChallenge thematicChallenge, IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<SocialChallenge> socialChallenges, IReadOnlyList<LocationChallenge> locationChallenges,
        ThematicChallenge? previous, DateTime now)
    {
        thematicChallenge.Publish(now);

        if (quizzes.Count + socialChallenges.Count + locationChallenges.Count < MinChainLength)
        {
            throw new DomainException($"A thematic challenge requires at least {MinChainLength} challenges in its chain to be published.");
        }
        // P3: while the previous one of the same kind is current, its 7 days or month have not passed.
        // Weekly and monthly thematic challenges do not limit each other.
        if (previous is not null && previous.Kind == thematicChallenge.Kind && !previous.IsExpiredAt(now))
        {
            throw new DomainException($"The current {thematicChallenge.Kind.ToString().ToLowerInvariant()} thematic challenge \"{previous.Name}\" has not expired yet.");
        }

        foreach (var quiz in quizzes)
        {
            quiz.PublishWithThematicChallenge();
        }
        foreach (var socialChallenge in socialChallenges)
        {
            socialChallenge.PublishWithThematicChallenge();
        }
    }
}
