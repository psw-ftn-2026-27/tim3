using Games.Application.LocationChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.LocationChallenges;
using Games.Domain.Locations;
using Shared.Domain.Exceptions;

namespace Games.Application.LocationChallengeAuthoring;

public sealed class LocationChallengeAuthoringService
{
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public LocationChallengeAuthoringService(
        ILocationChallengeRepository locationChallengeRepository,
        IThematicChallengeRepository thematicChallengeRepository,
        IUnitOfWork unitOfWork)
    {
        _locationChallengeRepository = locationChallengeRepository;
        _thematicChallengeRepository = thematicChallengeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreateLocationChallengeDto dto)
    {
        await EnsureChainEditableAsync(dto.ThematicChallengeId);
        var startLocation = new Location(dto.StartLatitude, dto.StartLongitude);
        var locationChallenge = new LocationChallenge(dto.Name, startLocation,
            dto.ExperienceGained, ToHiddenPoints(dto.HiddenPoints), dto.ThematicChallengeId);

        _locationChallengeRepository.Add(locationChallenge);
        await _unitOfWork.SaveChangesAsync();

        return locationChallenge.Id;
    }

    public async Task UpdateAsync(Guid locationChallengeId, UpdateLocationChallengeDto dto)
    {
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);
        await EnsureChainEditableAsync(locationChallenge.ThematicChallengeId);

        var startLocation = new Location(dto.StartLatitude, dto.StartLongitude);
        locationChallenge.Update(dto.Name, startLocation,
            dto.ExperienceGained, ToHiddenPoints(dto.HiddenPoints));
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task DeleteAsync(Guid locationChallengeId)
    {
        var locationChallenge = await GetLocationChallengeAsync(locationChallengeId);
        await EnsureChainEditableAsync(locationChallenge.ThematicChallengeId);

        _locationChallengeRepository.Remove(locationChallenge);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<LocationChallenge> GetLocationChallengeAsync(Guid locationChallengeId)
    {
        var locationChallenge = await _locationChallengeRepository.GetByIdAsync(locationChallengeId);
        if (locationChallenge is null)
        {
            throw new NotFoundException($"Location challenge {locationChallengeId} does not exist.");
        }
        return locationChallenge;
    }

    // A challenge in a thematic challenge's chain is added, changed and removed only while that chain may change.
    private async Task EnsureChainEditableAsync(Guid? thematicChallengeId)
    {
        if (thematicChallengeId is null)
        {
            return;
        }

        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId.Value);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }
        thematicChallenge.EnsureChainEditable();
    }

    private static List<HiddenPoint> ToHiddenPoints(List<CreateHiddenPointDto> dtos)
    {
        return dtos
            .Select(dto => new HiddenPoint(dto.Photo, new Location(dto.Latitude, dto.Longitude)))
            .ToList();
    }
}
