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

    // The project name must start after a path separator, so Maps.Contracts does not match
    // GoogleMaps.Contracts.
    private static bool References(string module, string contractProject)
    {
        var reference = new Regex(@"[\\/]" + Regex.Escape(contractProject) + @"\.csproj");
        return SourceFiles.In(module, "*.csproj").Any(file => reference.IsMatch(File.ReadAllText(file)));
    }
}

public static class SourceFiles
{
    // bin and obj are looked for only below the folder, never in the path above it.
    public static IEnumerable<string> In(string folder, string pattern = "*.cs") =>
        Directory.GetFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(file => !Path.GetRelativePath(folder, file).Split(Path.DirectorySeparatorChar)
                .Any(part => part is "bin" or "obj"));
}
