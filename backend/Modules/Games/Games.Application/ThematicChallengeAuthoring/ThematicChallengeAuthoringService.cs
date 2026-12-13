using Games.Application.LocationChallenges;
using Games.Application.Quizzes;
using Games.Application.SocialChallenges;
using Games.Application.ThematicChallenges;
using Games.Domain.ThematicChallenges;
using Shared.Domain.Exceptions;

namespace Games.Application.ThematicChallengeAuthoring;

public sealed class ThematicChallengeAuthoringService
{
    private readonly IThematicChallengeRepository _thematicChallengeRepository;
    private readonly IQuizRepository _quizRepository;
    private readonly ISocialChallengeRepository _socialChallengeRepository;
    private readonly ILocationChallengeRepository _locationChallengeRepository;
    private readonly IUnitOfWork _unitOfWork;

    public ThematicChallengeAuthoringService(
        IThematicChallengeRepository thematicChallengeRepository,
        IQuizRepository quizRepository,
        ISocialChallengeRepository socialChallengeRepository,
        ILocationChallengeRepository locationChallengeRepository,
        IUnitOfWork unitOfWork)
    {
        _thematicChallengeRepository = thematicChallengeRepository;
        _quizRepository = quizRepository;
        _socialChallengeRepository = socialChallengeRepository;
        _locationChallengeRepository = locationChallengeRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Guid> CreateAsync(CreateThematicChallengeDto dto)
    {
        var place = new Place(dto.PlaceKind, dto.PlaceName);
        var thematicChallenge = new ThematicChallenge(dto.Name, dto.Description, place, dto.ExperienceGained, dto.Image);

        _thematicChallengeRepository.Add(thematicChallenge);
        await _unitOfWork.SaveChangesAsync();

        return thematicChallenge.Id;
    }

    public async Task UpdateAsync(Guid thematicChallengeId, UpdateThematicChallengeDto dto)
    {
        var thematicChallenge = await GetThematicChallengeAsync(thematicChallengeId);

        var place = new Place(dto.PlaceKind, dto.PlaceName);
        thematicChallenge.Update(dto.Name, dto.Description, place, dto.ExperienceGained, dto.Image);
        await _unitOfWork.SaveChangesAsync();
    }

    // Deleting a thematic challenge deletes every challenge in its chain, all in one save.
    public async Task DeleteAsync(Guid thematicChallengeId)
    {
        var thematicChallenge = await GetThematicChallengeAsync(thematicChallengeId);

        thematicChallenge.EnsureDeletable();
        await RemoveChainAsync(thematicChallengeId);
        _thematicChallengeRepository.Remove(thematicChallenge);
        await _unitOfWork.SaveChangesAsync();
    }

    // The chain is made of three aggregates, so each one's repository removes its own part.
    private async Task RemoveChainAsync(Guid thematicChallengeId)
    {
        foreach (var quiz in await _quizRepository.GetByThematicChallengeAsync(thematicChallengeId))
        {
            _quizRepository.Remove(quiz);
        }
        foreach (var socialChallenge in await _socialChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId))
        {
            _socialChallengeRepository.Remove(socialChallenge);
        }
        foreach (var locationChallenge in await _locationChallengeRepository.GetByThematicChallengeAsync(thematicChallengeId))
        {
            _locationChallengeRepository.Remove(locationChallenge);
        }
    }

    private async Task<ThematicChallenge> GetThematicChallengeAsync(Guid thematicChallengeId)
    {
        var thematicChallenge = await _thematicChallengeRepository.GetByIdAsync(thematicChallengeId);
        if (thematicChallenge is null)
        {
            throw new NotFoundException($"Thematic challenge {thematicChallengeId} does not exist.");
        }
        return thematicChallenge;
    }
}
