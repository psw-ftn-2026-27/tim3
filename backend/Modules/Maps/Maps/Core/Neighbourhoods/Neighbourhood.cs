using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Maps.Core.Neighbourhoods;

public sealed class Neighbourhood : AggregateRoot
{
    public string Name { get; private set; }
    public Boundary Boundary { get; private set; }

    private Neighbourhood()
    {
        Name = null!;
        Boundary = null!;
    }

    public Neighbourhood(string name, Boundary boundary) : base(Guid.NewGuid())
    {
        EnsureHasName(name);

        Name = name.Trim();
        Boundary = boundary;
    }

    public void Change(string name, Boundary boundary)
    {
        EnsureHasName(name);
        if (boundary.Points.Count != Boundary.Points.Count)
        {
            throw new DomainException("A change moves the points of a boundary, but does not add or remove them.");
        }

        Name = name.Trim();
        Boundary = boundary;
    }

    private static void EnsureHasName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A neighbourhood must have a name.");
        }
    }
}
