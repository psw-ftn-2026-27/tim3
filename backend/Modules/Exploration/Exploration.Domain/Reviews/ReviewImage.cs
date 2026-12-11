namespace Exploration.Domain.Reviews;

public sealed record ReviewImage
{
    public string Address { get; private init; }

    private ReviewImage()
    {
        Address = null!;
    }

    public ReviewImage(string address)
    {
        Address = address;
    }
}
