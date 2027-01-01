using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Maps.Contracts;
using Shared.Domain.Exceptions;

namespace Games.Application.ConquestChallengeAuthoring;

public sealed class ConquestChallengeAuthoringQueries
{
    private readonly IQuizReadRepository _quizReadRepository;
    private readonly ILocationChallengeReadRepository _locationChallengeReadRepository;
    private readonly IMapsApi _mapsApi;

    public ConquestChallengeAuthoringQueries(
        IQuizReadRepository quizReadRepository,
        ILocationChallengeReadRepository locationChallengeReadRepository,
        IMapsApi mapsApi)
    {
        _quizReadRepository = quizReadRepository;
        _locationChallengeReadRepository = locationChallengeReadRepository;
        _mapsApi = mapsApi;
    }

    public async Task<QuizConquestDto> GetQuizConquestAsync(Guid quizId)
    {
        var quiz = await _quizReadRepository.GetLocatedAsync(quizId);
        if (quiz is null)
        {
            throw new NotFoundException($"Quiz {quizId} does not exist.");
        }
        if (quiz.Location is null)
        {
            return new QuizConquestDto(quiz.IsForConquest, false, null);
        }

        return new QuizConquestDto(quiz.IsForConquest, true, await FindNeighbourhoodNameAsync(quiz.Location));
    }

    public async Task<LocationChallengeConquestDto> GetLocationChallengeConquestAsync(Guid locationChallengeId)
    {
        var locationChallenge = await _locationChallengeReadRepository.GetLocatedAsync(locationChallengeId);
        if (locationChallenge is null)
        {
            throw new NotFoundException($"Location challenge {locationChallengeId} does not exist.");
        }

        return new LocationChallengeConquestDto(
            locationChallenge.IsForConquest, await FindNeighbourhoodNameAsync(locationChallenge.StartLocation));
    }

    public async Task<ConquestOverviewDto> GetConquestOverviewAsync()
    {
        var quizzes = await _quizReadRepository.GetForConquestAsync();
        var locationChallenges = await _locationChallengeReadRepository.GetForConquestAsync();
        var neighbourhoods = await _mapsApi.GetNeighbourhoodsAsync();

        // Maps answers in the order of the locations, so the answers for the quizzes come first. A quiz used for
        // conquest always has a location.
        var locations = quizzes.Select(quiz => ToMapLocation(quiz.Location!))
            .Concat(locationChallenges.Select(locationChallenge => ToMapLocation(locationChallenge.StartLocation)))
            .ToList();
        var neighbourhoodIds = await _mapsApi.FindNeighbourhoodIdsAsync(locations);

        // The key is null for the challenges outside every neighbourhood.
        var quizzesByNeighbourhood = quizzes
            .Zip(neighbourhoodIds.Take(quizzes.Count))
            .ToLookup(pair => pair.Second, pair => new ConquestQuizDto(pair.First.Id, pair.First.Title, pair.First.Status));
        var locationChallengesByNeighbourhood = locationChallenges
            .Zip(neighbourhoodIds.Skip(quizzes.Count))
            .ToLookup(pair => pair.Second, pair => new ConquestLocationChallengeDto(pair.First.Id, pair.First.Name));

        return new ConquestOverviewDto(
            neighbourhoods
                .Select(neighbourhood => new ConquestNeighbourhoodDto(
                    neighbourhood.Id,
                    neighbourhood.Name,
                    quizzesByNeighbourhood[neighbourhood.Id].ToList(),
                    locationChallengesByNeighbourhood[neighbourhood.Id].ToList()))
                .ToList(),
            quizzesByNeighbourhood[null].ToList(),
            locationChallengesByNeighbourhood[null].ToList());
    }

    private async Task<string?> FindNeighbourhoodNameAsync(LocationDto location)
    {
        var neighbourhoodIds = await _mapsApi.FindNeighbourhoodIdsAsync([ToMapLocation(location)]);
        var neighbourhoodId = neighbourhoodIds.Single();
        if (neighbourhoodId is null)
        {
            return null;
        }

        var neighbourhoods = await _mapsApi.GetNeighbourhoodsAsync();
        return neighbourhoods.SingleOrDefault(neighbourhood => neighbourhood.Id == neighbourhoodId)?.Name;
    }

    private static MapLocation ToMapLocation(LocationDto location) => new(location.Latitude, location.Longitude);
}
