using System.Text.Encodings.Web;
using System.Text.Json;
using ContractSurface;

// dotnet run --project .github/contracts/ContractSurface -- <base root> <head root>
//
// Compares the public surface of every *.Contracts project between two checkouts and, for each
// change that breaks existing code, lists the modules of the base that use it. Always exits 0 and
// writes JSON to stdout; an error goes into the JSON, because this check is soft (P4).

var json = new JsonSerializerOptions
{
    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    WriteIndented = true,
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
};

try
{
    if (args.Length != 2) throw new ArgumentException("upotreba: ContractSurface <osnova> <vrh>");
    var (baseRoot, headRoot) = (args[0], args[1]);

    var changes = SurfaceComparer.Compare(SurfaceReader.ReadRepository(baseRoot), SurfaceReader.ReadRepository(headRoot));
    var consumers = new ConsumerFinder(baseRoot);
    var breaking = changes
        .Where(c => c.BreaksExistingCode)
        .Select(c => new
        {
            c.Kind, c.Project, c.Type, c.Member, c.Before, c.After,
            Consumers = consumers.Find(c.Project, c.Type)
        })
        .ToList();

    Console.WriteLine(JsonSerializer.Serialize(new
    {
        Status = "ok",
        Added = changes.Count(c => !c.BreaksExistingCode),
        Changes = breaking
    }, json));
}
catch (Exception e)
{
    Console.WriteLine(JsonSerializer.Serialize(new { Status = "error", Error = e.Message }, json));
}
