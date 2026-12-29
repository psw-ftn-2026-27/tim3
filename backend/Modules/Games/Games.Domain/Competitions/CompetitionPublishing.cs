using Games.Domain.LocationChallenges;
using Games.Domain.Quizzes;
using Games.Domain.SocialChallenges;
using Shared.Domain.Exceptions;

namespace Games.Domain.Competitions;

// Publishing a competition needs the competition and every challenge in its chain, so the rules that span them live here.
public sealed class CompetitionPublishing
{
    // P4, P5: the competition and its chain are published together, and the first chained challenge that cannot be
    // published stops the publication with a message naming it.
    // A location challenge has no status and is always ready, so it only counts towards the chain.
    public void Publish(Competition competition, IReadOnlyList<Quiz> quizzes,
        IReadOnlyList<SocialChallenge> socialChallenges, IReadOnlyList<LocationChallenge> locationChallenges)
    {
        if (quizzes.Count + socialChallenges.Count + locationChallenges.Count == 0)
        {
            throw new DomainException("A competition requires at least 1 challenge in its chain to be published.");
        }

        competition.Publish();
        foreach (var quiz in quizzes)
        {
            quiz.PublishWithChain();
        }
        foreach (var socialChallenge in socialChallenges)
        {
            socialChallenge.PublishWithChain();
        }
    }
}
