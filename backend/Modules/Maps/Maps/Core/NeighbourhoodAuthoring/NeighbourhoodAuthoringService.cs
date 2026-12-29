using Maps.Core.Neighbourhoods;
using Maps.Core.UserPositions;
using Shared.Domain.Exceptions;

namespace Maps.Core.NeighbourhoodAuthoring;

public sealed class NeighbourhoodAuthoringService
{
    private readonly INeighbourhoodRepository _neighbourhoodRepository;
    private readonly IUnitOfWork _unitOfWork;

    public NeighbourhoodAuthoringService(INeighbourhoodRepository neighbourhoodRepository, IUnitOfWork unitOfWork)
    {
        _neighbourhoodRepository = neighbourhoodRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> AddAsync(SaveNeighbourhoodDto dto)
    {
        var neighbourhood = new Neighbourhood(dto.Name, ToBoundary(dto.Points));
        var neighbourhoods = await _neighbourhoodRepository.GetAllAsync();
        NeighbourhoodPolicy.EnsureFitsAmong(neighbourhood, neighbourhoods);

        _neighbourhoodRepository.Add(neighbourhood);
        await _unitOfWork.SaveChangesAsync();

        return neighbourhood.Id;
    }

    public async Task ChangeAsync(Guid neighbourhoodId, SaveNeighbourhoodDto dto)
    {
        var neighbourhood = await GetNeighbourhoodAsync(neighbourhoodId);
        var neighbourhoods = await _neighbourhoodRepository.GetAllAsync();

        neighbourhood.Change(dto.Name, ToBoundary(dto.Points));
        NeighbourhoodPolicy.EnsureFitsAmong(neighbourhood, neighbourhoods);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid neighbourhoodId)
    {
        var neighbourhood = await GetNeighbourhoodAsync(neighbourhoodId);

        _neighbourhoodRepository.Remove(neighbourhood);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Neighbourhood> GetNeighbourhoodAsync(Guid neighbourhoodId)
    {
        return await _neighbourhoodRepository.GetByIdAsync(neighbourhoodId)
            ?? throw new NotFoundException($"Neighbourhood {neighbourhoodId} does not exist.");
    }

    private static Boundary ToBoundary(List<BoundaryPointDto> points)
    {
        return new Boundary(points.Select(point => new Coordinates(point.Latitude, point.Longitude)));
    }
}
