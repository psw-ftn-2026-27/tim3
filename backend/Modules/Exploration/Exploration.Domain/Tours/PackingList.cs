namespace Exploration.Domain.Tours;

// What to bring for a visit, derived only from the tour and the assessed hours. An empty list means
// that nothing special is needed.
public sealed record PackingList
{
    public TourDifficulty Difficulty { get; }
    public TransportTime TransportTime { get; }
    public SlotAssessment Assessment { get; }

    public PackingList(TourDifficulty difficulty, TransportTime transportTime, SlotAssessment assessment)
    {
        Difficulty = difficulty;
        TransportTime = transportTime;
        Assessment = assessment;
    }

    // Always in the same order, each kind at most once.
    public List<PackingItem> Items
    {
        get
        {
            PackingItem?[] items = [RaincoatOrUmbrella(), WaterproofShoes(), Water(), SunProtection(), WarmJacket(), Gloves()];
            return items.OfType<PackingItem>().ToList();
        }
    }

    private bool IsHard => Difficulty == TourDifficulty.Hard;
    private bool IsWalking => TransportTime.Transport == TransportMode.Walking;
    private bool IsBicycle => TransportTime.Transport == TransportMode.Bicycle;

    // An umbrella is of no use in a storm, in wind or on a bicycle, so a raincoat replaces it there.
    // Wind and the bicycle matter only when it rains.
    private PackingItem? RaincoatOrUmbrella()
    {
        var storm = WeatherReasons(PackingReasonKind.Thunderstorm, hour => hour.IsStormy);
        var rain = WeatherReasons(PackingReasonKind.Rain, hour => hour.IsRainy);
        var windyRain = WeatherReasons(PackingReasonKind.Wind, hour => hour.IsRainy && hour.IsWindy);
        var isRainyRide = rain.Count > 0 && IsBicycle;

        if (storm.Count > 0 || windyRain.Count > 0 || isRainyRide)
        {
            List<PackingReason> reasons = [.. storm, .. rain, .. windyRain];
            if (isRainyRide)
            {
                reasons.Add(PackingReason.FromTour(PackingReasonKind.BicycleTour));
            }
            return new PackingItem(PackingItemKind.Raincoat, reasons);
        }
        return rain.Count > 0 ? new PackingItem(PackingItemKind.Umbrella, rain) : null;
    }

    // Snow calls for them on any walk, rain only on a hard one.
    private PackingItem? WaterproofShoes()
    {
        if (!IsWalking)
        {
            return null;
        }

        var reasons = new List<PackingReason>();
        var rain = WeatherReasons(PackingReasonKind.Rain, hour => hour.IsRainy);
        var isHardRainyWalk = IsHard && rain.Count > 0;
        if (isHardRainyWalk)
        {
            reasons.AddRange(rain);
        }
        reasons.AddRange(WeatherReasons(PackingReasonKind.Snow, hour => hour.IsSnowy));
        if (reasons.Count == 0)
        {
            return null;
        }

        if (isHardRainyWalk)
        {
            reasons.Add(PackingReason.FromTour(PackingReasonKind.HardTour));
        }
        reasons.Add(PackingReason.FromTour(PackingReasonKind.WalkingTour));
        return new PackingItem(PackingItemKind.WaterproofShoes, reasons);
    }

    private PackingItem? Water()
    {
        var reasons = LongHeatReasons();
        if (IsHard && (IsWalking || IsBicycle))
        {
            reasons.Add(PackingReason.FromTour(PackingReasonKind.HardTour));
            reasons.Add(PackingReason.FromTour(IsWalking ? PackingReasonKind.WalkingTour : PackingReasonKind.BicycleTour));
        }
        return reasons.Count > 0 ? new PackingItem(PackingItemKind.Water, reasons) : null;
    }

    private PackingItem? SunProtection()
    {
        var reasons = LongHeatReasons();
        return reasons.Count > 0 ? new PackingItem(PackingItemKind.SunProtection, reasons) : null;
    }

    private PackingItem? WarmJacket()
    {
        var cold = WeatherReasons(PackingReasonKind.Cold, hour => hour.IsCold);
        return cold.Count > 0 ? new PackingItem(PackingItemKind.WarmJacket, cold) : null;
    }

    private PackingItem? Gloves()
    {
        var cold = WeatherReasons(PackingReasonKind.Cold, hour => hour.IsCold);
        return cold.Count > 0 && IsBicycle
            ? new PackingItem(PackingItemKind.Gloves, [.. cold, PackingReason.FromTour(PackingReasonKind.BicycleTour)])
            : null;
    }

    // Empty unless the tour is long and some of its hours are hot.
    private List<PackingReason> LongHeatReasons()
    {
        var heat = WeatherReasons(PackingReasonKind.Heat, hour => hour.IsHot);
        return heat.Count > 0 && TransportTime.IsLong
            ? [.. heat, PackingReason.FromTour(PackingReasonKind.LongTour)]
            : [];
    }

    // Each separate period is a reason of its own.
    private List<PackingReason> WeatherReasons(PackingReasonKind kind, Func<HourWeather, bool> condition)
    {
        return Assessment.PeriodsWhere(condition)
            .Select(period => PackingReason.FromWeather(kind, period))
            .ToList();
    }
}
