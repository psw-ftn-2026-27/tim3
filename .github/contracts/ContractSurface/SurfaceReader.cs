using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ContractSurface;

// Reads the public surface of every *.Contracts project from source, without restore or
// build: a contract references nothing, so its syntax is enough, and no code from the PR runs.
public static class SurfaceReader
{
    public static List<ContractMember> ReadRepository(string repositoryRoot)
    {
        var members = new List<ContractMember>();
        var modules = Path.Combine(repositoryRoot, "backend", "Modules");
        if (!Directory.Exists(modules)) return members;

        foreach (var projectFolder in Directory.GetDirectories(modules, "*.Contracts", SearchOption.AllDirectories))
        {
            var project = Path.GetFileName(projectFolder);
            foreach (var file in SourceFiles.In(projectFolder))
                members.AddRange(ReadSource(project, File.ReadAllText(file)));
        }
        // A partial type split across files gives the same key in each file.
        return Merge(members);
    }

    public static List<ContractMember> ReadSource(string project, string source)
    {
        var root = CSharpSyntaxTree.ParseText(source).GetCompilationUnitRoot();
        var members = new List<ContractMember>();

        foreach (var type in root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>().Where(IsVisible))
        {
            var name = TypeName(type);
            members.Add(new ContractMember(project, name, null, TypeShape(type)));
            members.AddRange(MembersOf(type).Select(m => new ContractMember(project, name, m.Key, m.Shape)));
        }

        foreach (var del in root.DescendantNodes().OfType<DelegateDeclarationSyntax>().Where(IsVisible))
        {
            var shape = $"delegate {Text(del.ReturnType)}({Parameters(del.ParameterList)})";
            members.Add(new ContractMember(project, TypeName(del), null, shape));
        }

        return Merge(members);
    }

    // Overloads with the same name and parameter count share a key, so their shapes are kept
    // together, each once; SurfaceComparer treats them as a set.
    private static List<ContractMember> Merge(IEnumerable<ContractMember> members) =>
        members
            .GroupBy(m => m.Key)
            .Select(g => g.First() with
            {
                Shape = string.Join(ContractMember.ShapeSeparator, g.SelectMany(m => m.Shapes).Distinct().Order())
            })
            .ToList();

    private static IEnumerable<(string Key, string Shape)> MembersOf(BaseTypeDeclarationSyntax type)
    {
        if (type is EnumDeclarationSyntax e)
        {
            foreach (var value in e.Members) yield return (value.Identifier.Text, "");
            yield break;
        }

        var inInterface = type is InterfaceDeclarationSyntax;
        foreach (var member in ((TypeDeclarationSyntax)type).Members)
        {
            if (!IsPublic(member.Modifiers, inInterface)) continue;
            switch (member)
            {
                case MethodDeclarationSyntax m:
                    yield return ($"{m.Identifier.Text}({m.ParameterList.Parameters.Count})",
                        $"{Text(m.ReturnType)}({Parameters(m.ParameterList)})");
                    break;
                case ConstructorDeclarationSyntax c:
                    yield return ($".ctor({c.ParameterList.Parameters.Count})", $"({Parameters(c.ParameterList)})");
                    break;
                case PropertyDeclarationSyntax p:
                    yield return (p.Identifier.Text, Text(p.Type));
                    break;
                case IndexerDeclarationSyntax i:
                    yield return ($"this[{i.ParameterList.Parameters.Count}]", $"{Text(i.Type)}[{Parameters(i.ParameterList)}]");
                    break;
                case FieldDeclarationSyntax f:
                    foreach (var v in f.Declaration.Variables) yield return (v.Identifier.Text, Text(f.Declaration.Type));
                    break;
                case EventFieldDeclarationSyntax ev:
                    foreach (var v in ev.Declaration.Variables) yield return (v.Identifier.Text, "event " + Text(ev.Declaration.Type));
                    break;
                case EventDeclarationSyntax ev:
                    yield return (ev.Identifier.Text, "event " + Text(ev.Type));
                    break;
            }
        }
    }

    // A positional parameter added to a record changes its constructor and Deconstruct, so the
    // positional parameters belong to the type's shape.
    private static string TypeShape(BaseTypeDeclarationSyntax type) => type switch
    {
        RecordDeclarationSyntax r => $"{RecordKind(r)}({Parameters(r.ParameterList, withNames: true)})",
        InterfaceDeclarationSyntax => "interface",
        StructDeclarationSyntax s => $"struct{PrimaryConstructor(s)}",
        ClassDeclarationSyntax c => $"class{PrimaryConstructor(c)}",
        EnumDeclarationSyntax => "enum",
        _ => type.Kind().ToString()
    };

    private static string PrimaryConstructor(TypeDeclarationSyntax t) =>
        t.ParameterList is null ? "" : $"({Parameters(t.ParameterList, withNames: true)})";

    private static string RecordKind(RecordDeclarationSyntax r) =>
        r.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword) ? "record struct" : "record";

    private static string Parameters(BaseParameterListSyntax? list, bool withNames = false) =>
        list is null
            ? ""
            : string.Join(", ", list.Parameters.Select(p =>
                withNames ? $"{Text(p.Type)} {p.Identifier.Text}" : Text(p.Type)));

    // Nullability is not compared, so `?` is dropped; whitespace never matters.
    private static string Text(TypeSyntax? type) =>
        type is null ? "" : new string(type.ToString().Where(c => !char.IsWhiteSpace(c) && c != '?').ToArray());

    private static bool IsVisible(MemberDeclarationSyntax declaration)
    {
        for (SyntaxNode? node = declaration; node is not null; node = node.Parent)
        {
            if (node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax)
            {
                var member = (MemberDeclarationSyntax)node;
                var inInterface = member.Parent is InterfaceDeclarationSyntax;
                if (!IsPublic(member.Modifiers, inInterface)) return false;
            }
        }
        return true;
    }

    private static bool IsPublic(SyntaxTokenList modifiers, bool inInterface) =>
        modifiers.Any(SyntaxKind.PublicKeyword)
        || (inInterface && !modifiers.Any(SyntaxKind.PrivateKeyword) && !modifiers.Any(SyntaxKind.ProtectedKeyword)
            && !modifiers.Any(SyntaxKind.InternalKeyword));

    private static string TypeName(MemberDeclarationSyntax declaration)
    {
        var parts = new List<string>();
        for (SyntaxNode? node = declaration; node is not null; node = node.Parent)
        {
            switch (node)
            {
                case TypeDeclarationSyntax t:
                    parts.Add(Arity(t.Identifier.Text, t.TypeParameterList));
                    break;
                case EnumDeclarationSyntax e:
                    parts.Add(e.Identifier.Text);
                    break;
                case DelegateDeclarationSyntax d:
                    parts.Add(Arity(d.Identifier.Text, d.TypeParameterList));
                    break;
                case BaseNamespaceDeclarationSyntax n:
                    parts.Add(n.Name.ToString());
                    break;
            }
        }
        parts.Reverse();
        return string.Join(".", parts);
    }

    private static string Arity(string name, TypeParameterListSyntax? list) =>
        list is null ? name : $"{name}`{list.Parameters.Count}";
}
