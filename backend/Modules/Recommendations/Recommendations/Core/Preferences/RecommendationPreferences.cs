using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Recommendations.Core.Preferences;

// What one user does not want recommended (P4), and whether their data may be used to recommend to
// others. A user who never dismissed anything nor opted out has no record.
public sealed class RecommendationPreferences : AggregateRoot
{
    public Guid UserId { get; private set; }
    // The list changes only through DismissUser, so outside code gets a read-only view.
    private readonly List<Guid> _dismissedUserIds = [];
    public IReadOnlyList<Guid> DismissedUserIds => _dismissedUserIds.AsReadOnly();
    // The same holds for tours and DismissTour.
    private readonly List<Guid> _dismissedTourIds = [];
    public IReadOnlyList<Guid> DismissedTourIds => _dismissedTourIds.AsReadOnly();

    // While true, the user's links are not used in what others are recommended.
    public bool HasOptedOut { get; private set; }

    private RecommendationPreferences() { }

    public RecommendationPreferences(Guid userId) : base(Guid.NewGuid())
    {
        UserId = userId;
    }

    public void DismissUser(Guid dismissedUserId)
    {
        if (dismissedUserId == UserId)
        {
            throw new DomainException("You cannot dismiss yourself.");
        }
        if (!_dismissedUserIds.Contains(dismissedUserId))
        {
            _dismissedUserIds.Add(dismissedUserId);
        }
    }

    public void DismissTour(Guid tourId)
    {
        if (!_dismissedTourIds.Contains(tourId))
        {
            _dismissedTourIds.Add(tourId);
        }
    }

    public void OptOut()
    {
        HasOptedOut = true;
    }

    public void OptIn()
    {
        HasOptedOut = false;
    }
}
