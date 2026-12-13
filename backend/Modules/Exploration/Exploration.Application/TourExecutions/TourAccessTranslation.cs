using Exploration.Domain.TourExecutions;
using Payment.Contracts;

namespace Exploration.Application.TourExecutions;

// Payment answers with its contract type; Exploration's domain works with its own TourAccess,
// so the domain does not depend on Payment's contract.
public static class TourAccessTranslation
{
    public static TourAccess ToTourAccess(BuyerTourAccess access)
    {
        return access.Level switch
        {
            TourAccessLevel.Full => TourAccess.Full(),
            TourAccessLevel.Trial => TourAccess.Trial(access.FreeParts ?? 0),
            _ => TourAccess.None()
        };
    }
}
