using System.Text.RegularExpressions;

namespace ContractSurface;

// P3: a consumer of a changed member is a module, other than the owner, that references the
// contract project and whose code names the member's type. Referencing alone is not enough, so
// a module that never uses the changed type is not listed.
public sealed class ConsumerFinder
{
    private readonly string _modules;

    public ConsumerFinder(string repositoryRoot)
    {
        _modules = Path.Combine(repositoryRoot, "backend", "Modules");
    }

    public List<string> Find(string contractProject, string typeName)
    {
        if (!Directory.Exists(_modules)) return [];

        var owner = OwnerModule(contractProject);
        var simpleName = typeName.Split('.').Last().Split('`').First();
        var mention = new Regex($@"\b{Regex.Escape(simpleName)}\b");

        return Directory.GetDirectories(_modules)
            .Where(module => Path.GetFileName(module) != owner)
            .Where(module => References(module, contractProject))
            .Where(module => SourceFiles.In(module).Any(file => mention.IsMatch(File.ReadAllText(file))))
            .Select(Path.GetFileName)
            .OfType<string>()
            .Order()
            .ToList();
    }

    private string? OwnerModule(string contractProject) =>
        Directory.GetDirectories(_modules)
            .FirstOrDefault(module => Directory.Exists(Path.Combine(module, contractProject))) is { } folder
            ? Path.GetFileName(folder)
            : null;

    private static bool References(string module, string contractProject) =>
        Directory.GetFiles(module, "*.csproj", SearchOption.AllDirectories)
            .Where(SourceFiles.IsSource)
            .Any(file => File.ReadAllText(file).Contains($"{contractProject}.csproj"));
}

public static class SourceFiles
{
    public static IEnumerable<string> In(string folder) =>
        Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories).Where(IsSource);

    public static bool IsSource(string path)
    {
        var parts = path.Split(Path.DirectorySeparatorChar);
        return !parts.Contains("bin") && !parts.Contains("obj");
    }
}
