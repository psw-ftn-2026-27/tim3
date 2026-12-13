namespace ContractSurface.Tests;

public sealed class ConsumerFinderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "contract-surface-" + Guid.NewGuid());

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string path, string content)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    [Fact]
    public void Module_that_references_the_contract_but_not_the_type_and_the_owner_are_not_consumers()
    {
        const string reference = """<ProjectReference Include="..\..\Maps\Maps.Contracts\Maps.Contracts.csproj" />""";
        Write("backend/Modules/Maps/Maps.Contracts/Place.cs", "public record Place(string City);");
        Write("backend/Modules/Maps/Maps/PlaceService.cs", "class PlaceService { Place p; }");
        Write("backend/Modules/Games/Games.Application/Games.Application.csproj", reference);
        Write("backend/Modules/Games/Games.Application/QuizService.cs", "class QuizService { Place place; }");
        Write("backend/Modules/Social/Social.Application/Social.Application.csproj", reference);
        Write("backend/Modules/Social/Social.Application/BlogService.cs", "class BlogService { CurrentPosition p; }");
        Write("backend/Modules/Payment/Payment.Application/Payment.Application.csproj", "");
        Write("backend/Modules/Payment/Payment.Application/Cart.cs", "class Cart { Place place; }");

        var consumers = new ConsumerFinder(_root).Find("Maps.Contracts", "Maps.Contracts.Place");

        Assert.Equal(["Games"], consumers);
    }
}
