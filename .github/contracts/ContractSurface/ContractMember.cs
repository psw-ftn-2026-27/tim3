namespace ContractSurface;

// One public member of a contract, or the type itself (Member is null). Two members are the
// same member when their keys are equal; Shape is what the member carries (kind of type,
// property type, return type, parameter types, positional parameters of a record).
public sealed record ContractMember(string Project, string Type, string? Member, string Shape)
{
    public const string ShapeSeparator = " | ";

    public string Key => Member is null ? $"{Project}|{Type}" : $"{Project}|{Type}|{Member}";

    // Overloads with the same key carry one shape each.
    public IReadOnlyList<string> Shapes => Shape.Split(ShapeSeparator);
}

public sealed record ContractChange(string Kind, string Project, string Type, string? Member,
    string? Before, string? After)
{
    public const string Added = "added";
    public const string Removed = "removed";
    public const string Changed = "changed";

    public bool BreaksExistingCode => Kind != Added;
}
