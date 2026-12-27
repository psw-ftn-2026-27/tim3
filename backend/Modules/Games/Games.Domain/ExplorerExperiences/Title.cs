namespace Games.Domain.ExplorerExperiences;

// A title an explorer reaches with enough total XP. The list is fixed, ordered by the XP required, and not stored.
public sealed record Title
{
    public static readonly IReadOnlyList<Title> All =
    [
        new("Rookie", 0),
        new("Wanderer", 500),
        new("Explorer", 1500),
        new("Adventurer", 3000),
        new("Pioneer", 6000),
        new("Conqueror", 10000),
        new("Legend", 20000)
    ];

    public string Name { get; }
    public int RequiredExperience { get; }

    private Title(string name, int requiredExperience)
    {
        Name = name;
        RequiredExperience = requiredExperience;
    }

    // P5: the highest title whose required XP the total has reached.
    public static Title For(int totalExperience) =>
        All.Last(title => title.RequiredExperience <= totalExperience);

    // Every title whose required XP the total has reached, from the first to the highest.
    public static IReadOnlyList<Title> EarnedWith(int totalExperience) =>
        All.Where(title => title.RequiredExperience <= totalExperience).ToList();

    // P6: the title after the given one, or none after the last.
    public static Title? NextAfter(Title title) =>
        All.FirstOrDefault(next => next.RequiredExperience > title.RequiredExperience);
}
