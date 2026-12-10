using Exploration.Application.Tours;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TrialOffering;

// Exploration saves nothing here: the trial offer lives in Payment's product of the tour.
public sealed class TrialOfferingService
{
    private readonly ITourRepository _tourRepository;
    private readonly IPaymentApi _paymentApi;

    public TrialOfferingService(ITourRepository tourRepository, IPaymentApi paymentApi)
    {
        _tourRepository = tourRepository;
        _paymentApi = paymentApi;
    }

    public async Task OfferTrialAsync(Guid tourId, Guid authorId, OfferTrialDto dto)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        tour.EnsureTrialFits(dto.FreeKeyPoints);
        await _paymentApi.OfferTrialAsync(tour.Id, authorId, dto.FreeKeyPoints);
    }

    public async Task WithdrawTrialAsync(Guid tourId, Guid authorId)
    {
        var tour = await GetOwnedTourAsync(tourId, authorId);

        await _paymentApi.WithdrawTrialAsync(tour.Id, authorId);
    }

    private async Task<Tour> GetOwnedTourAsync(Guid tourId, Guid authorId)
    {
        var tour = await _tourRepository.GetByIdAsync(tourId);
        if (tour is null || tour.AuthorId != authorId)
        {
            throw new NotFoundException($"Tour {tourId} does not exist.");
        }
        return tour;
    }
}
