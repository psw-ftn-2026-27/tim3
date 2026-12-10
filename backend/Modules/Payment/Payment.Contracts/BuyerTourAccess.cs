namespace Payment.Contracts;

// What a buyer may do with a tour: full access when the tour is purchased, trial access to the
// first free parts while a trial is active, and no access otherwise. For a tour, one part is one
// key point. FreeParts is set only for trial access.
public sealed record BuyerTourAccess(TourAccessLevel Level, int? FreeParts)
{
    public static BuyerTourAccess Full()
    {
        return new BuyerTourAccess(TourAccessLevel.Full, null);
    }

    public static BuyerTourAccess Trial(int freeParts)
    {
        return new BuyerTourAccess(TourAccessLevel.Trial, freeParts);
    }

    public static BuyerTourAccess None()
    {
        return new BuyerTourAccess(TourAccessLevel.None, null);
    }
}
