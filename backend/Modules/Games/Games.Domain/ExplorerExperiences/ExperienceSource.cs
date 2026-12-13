namespace Games.Domain.ExplorerExperiences;

// P3: only the kinds of challenges that award XP today are sources. A solved thematic challenge awards
// the bonus for its whole chain.
public enum ExperienceSource
{
    Quiz,
    LocationChallenge,
    SocialChallenge,
    ThematicChallenge
}
