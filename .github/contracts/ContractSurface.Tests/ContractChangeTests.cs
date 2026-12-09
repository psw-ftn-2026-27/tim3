namespace ContractSurface.Tests;

public class ContractChangeTests
{
    private static List<ContractChange> Compare(string before, string after) =>
        SurfaceComparer.Compare(
            SurfaceReader.ReadSource("Games.Contracts", before),
            SurfaceReader.ReadSource("Games.Contracts", after));

    private static List<ContractChange> Breaking(string before, string after) =>
        Compare(before, after).Where(c => c.BreaksExistingCode).ToList();

    [Fact]
    public void New_type_and_new_interface_member_do_not_break_existing_code()
    {
        const string before = "namespace Games.Contracts; public interface IGamesApi { Task<int> CountAsync(); }";
        const string after = "namespace Games.Contracts; public interface IGamesApi { Task<int> CountAsync(); Task<bool> ExistsAsync(Guid id); } public record Quiz(Guid Id);";

        Assert.Empty(Breaking(before, after));
        Assert.Equal(2, Compare(before, after).Count(c => c.Kind == ContractChange.Added));
    }

    [Fact]
    public void Removed_member_is_removed_and_new_return_type_is_changed()
    {
        const string before = "namespace Games.Contracts; public interface IGamesApi { Task<int> CountAsync(); Task<string> NameAsync(Guid id); }";
        const string after = "namespace Games.Contracts; public interface IGamesApi { Task<long> CountAsync(); }";

        var changes = Breaking(before, after);

        Assert.Contains(changes, c => c.Kind == ContractChange.Removed && c.Member == "NameAsync(1)");
        Assert.Contains(changes, c => c.Kind == ContractChange.Changed && c.Member == "CountAsync(0)");
    }

    [Fact]
    public void Changed_parameter_type_with_same_count_is_changed_not_removed_and_added()
    {
        const string before = "namespace Games.Contracts; public interface IGamesApi { Task FindAsync(Guid id); }";
        const string after = "namespace Games.Contracts; public interface IGamesApi { Task FindAsync(long id); }";

        var change = Assert.Single(Compare(before, after));

        Assert.Equal(ContractChange.Changed, change.Kind);
    }

    [Fact]
    public void Positional_parameter_added_to_record_is_changed()
    {
        const string before = "namespace Games.Contracts; public sealed record Place(string City);";
        const string after = "namespace Games.Contracts; public sealed record Place(string City, string Country);";

        var change = Assert.Single(Compare(before, after));

        Assert.Equal((ContractChange.Changed, "Games.Contracts.Place"), (change.Kind, change.Type));
    }

    [Fact]
    public void Removed_type_is_reported_once_without_its_members()
    {
        const string before = "namespace Games.Contracts; public interface IGamesApi { Task A(); Task B(); }";

        var change = Assert.Single(Breaking(before, "namespace Games.Contracts;"));

        Assert.Null(change.Member);
    }
}
