namespace Maps.Core.Neighbourhoods;

public interface INeighbourhoodRepository
{
    Task<Neighbourhood?> GetByIdAsync(Guid id);
    Task<List<Neighbourhood>> GetAllAsync();
    void Add(Neighbourhood neighbourhood);
    void Remove(Neighbourhood neighbourhood);
}
