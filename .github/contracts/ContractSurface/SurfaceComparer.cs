namespace ContractSurface;

// P1: a key that is new on the head is added and breaks nothing. P2: a key missing on the head is
// removed (a rename shows as removed plus added), and the same key with a different shape is a
// changed type. Overloads sharing a key are a set: a new overload next to the old ones is an
// addition, and only a base overload missing on the head is a change.
public static class SurfaceComparer
{
    public static List<ContractChange> Compare(IEnumerable<ContractMember> before, IEnumerable<ContractMember> after)
    {
        var old = before.ToDictionary(m => m.Key);
        var now = after.ToDictionary(m => m.Key);
        var changes = new List<ContractChange>();

        foreach (var (key, member) in old)
        {
            if (!now.TryGetValue(key, out var current))
            {
                // The members of a removed type are not listed again: removing the type says it all.
                if (member.Member is not null && !now.ContainsKey($"{member.Project}|{member.Type}")) continue;
                changes.Add(new ContractChange(ContractChange.Removed, member.Project, member.Type, member.Member, member.Shape, null));
            }
            else if (member.Shapes.Except(current.Shapes).Any())
            {
                changes.Add(new ContractChange(ContractChange.Changed, member.Project, member.Type, member.Member, member.Shape, current.Shape));
            }
            else if (current.Shapes.Except(member.Shapes).Any())
            {
                changes.Add(new ContractChange(ContractChange.Added, member.Project, member.Type, member.Member, member.Shape, current.Shape));
            }
        }

        foreach (var (key, member) in now)
        {
            if (!old.ContainsKey(key))
                changes.Add(new ContractChange(ContractChange.Added, member.Project, member.Type, member.Member, null, member.Shape));
        }

        return changes.OrderBy(c => c.Project).ThenBy(c => c.Type).ThenBy(c => c.Member).ToList();
    }
}
