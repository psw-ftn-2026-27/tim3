using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourBrowsing;

public sealed class TourBrowsingQueries
{
    private readonly ITourReadRepository _tourReadRepository;
    private readonly IPaymentApi _paymentApi;

    public TourBrowsingQueries(ITourReadRepository tourReadRepository, IPaymentApi paymentApi)
    {
        _tourReadRepository = tourReadRepository;
        _paymentApi = paymentApi;
    }

    public async Task<PageResult<PublishedTourDto>> GetPublishedAsync(int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var published = await _tourReadRepository.GetPublishedAsync(page, pageSize);
        var prices = await _paymentApi.GetPricesByTourIdsAsync(published.Items.Select(tour => tour.Id).ToList());
        var items = published.Items.Select(tour => new PublishedTourDto(
            tour.Id, tour.AuthorId, tour.Name, tour.Description, tour.Difficulty, tour.Tags, tour.Status,
            tour.PublishedAt, tour.ArchivedAt, tour.RecommendedGroupSize, tour.TransportTimes,
            prices.TryGetValue(tour.Id, out var price) ? price : null)).ToList();
        return new PageResult<PublishedTourDto>(items, published.TotalCount);
    }

    public async Task<TourPreviewDto> GetPreviewAsync(Guid tourId, Guid userId)
    {
        var preview = await _tourReadRepository.GetPreviewAsync(tourId, userId);
        if (preview is null)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }

        var prices = await _paymentApi.GetPricesByTourIdsAsync([tourId]);
        var trial = await _paymentApi.GetTrialStatusAsync(userId, tourId);
        // Full access to a tour the user does not own comes from an Epic subscription.
        var access = await _paymentApi.GetTourAccessAsync(userId, tourId);
        var owns = await _paymentApi.OwnsTourAsync(userId, tourId);
        return preview with
        {
            PriceInEc = prices.TryGetValue(tourId, out var price) ? price : null,
            Trial = ToTrialDto(trial, preview.Status),
            OpensWithSubscription = access.Level == TourAccessLevel.Full && !owns
                && !preview.IsOwnTour && preview.Status == TourStatus.Published
        };
    }

    public async Task<PageResult<TourDto>> GetMyPurchasedToursAsync(Guid userId, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var tourIds = await _paymentApi.GetPurchasedTourIdsAsync(userId);
        return await _tourReadRepository.GetByIdsAsync(tourIds, page, pageSize);
    }

    public async Task<PurchasedTourDetailsDto> GetPurchasedTourDetailsAsync(Guid userId, Guid tourId)
    {
        if (!await _paymentApi.OwnsTourAsync(userId, tourId))
        {
            throw new NotFoundException("Purchased tour is unavailable.");
        }

        var tour = await _tourReadRepository.GetByIdAsync(tourId)
            ?? throw new NotFoundException("Purchased tour is unavailable.");
        var keyPoints = await _tourReadRepository.GetPurchasedKeyPointsAsync(tourId);
        return new PurchasedTourDetailsDto(tour, keyPoints);
    }

    // The trial is offered only for a published tour.
    private static TourTrialDto ToTrialDto(TrialStatus trial, TourStatus tourStatus)
    {
        var state = trial.State switch
        {
            TrialState.Active => TourTrialState.Active,
            TrialState.Expired => TourTrialState.Expired,
            _ => TourTrialState.None
        };
        var offeredFreeKeyPoints = tourStatus == TourStatus.Published ? trial.OfferedFreeParts : null;
        return new TourTrialDto(offeredFreeKeyPoints, state, trial.ExpiresAt);
    }
}
