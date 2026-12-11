using Exploration.Application.Reviews;
using Exploration.Application.TourExecutions;
using Exploration.Application.Tours;
using Exploration.Domain.Reviews;
using Exploration.Domain.TourExecutions;
using Exploration.Domain.Tours;
using Payment.Contracts;
using Shared.Domain.Exceptions;

namespace Exploration.Application.TourReviewing;

public sealed class TourReviewingService
{
    private readonly IReviewRepository _reviewRepository;
    private readonly ITourRepository _tourRepository;
    private readonly ITourExecutionRepository _tourExecutionRepository;
    private readonly ReviewPolicy _reviewPolicy;
    private readonly IPaymentApi _paymentApi;
    private readonly IUnitOfWork _unitOfWork;

    public TourReviewingService(
        IReviewRepository reviewRepository,
        ITourRepository tourRepository,
        ITourExecutionRepository tourExecutionRepository,
        ReviewPolicy reviewPolicy,
        IPaymentApi paymentApi,
        IUnitOfWork unitOfWork)
    {
        _reviewRepository = reviewRepository;
        _tourRepository = tourRepository;
        _tourExecutionRepository = tourExecutionRepository;
        _reviewPolicy = reviewPolicy;
        _paymentApi = paymentApi;
        _unitOfWork = unitOfWork;
    }

    public async Task WriteAsync(Guid tourId, Guid touristId, ReviewInputDto dto)
    {
        var now = DateTime.UtcNow;
        var tour = await GetTourAsync(tourId);
        var access = await GetAccessAsync(touristId, tourId);
        var executions = await _tourExecutionRepository.GetAllOfTouristForTourAsync(touristId, tourId);
        var existingReview = await _reviewRepository.GetByTourAndTouristAsync(tourId, touristId);

        var review = _reviewPolicy.Write(access, tour, executions, existingReview, touristId,
            new Rating(dto.Rating), dto.Comment, ToImages(dto), now);
        _reviewRepository.Add(review);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task EditAsync(Guid tourId, Guid touristId, ReviewInputDto dto)
    {
        var now = DateTime.UtcNow;
        var tour = await GetTourAsync(tourId);
        var access = await GetAccessAsync(touristId, tourId);
        var executions = await _tourExecutionRepository.GetAllOfTouristForTourAsync(touristId, tourId);
        var review = await _reviewRepository.GetByTourAndTouristAsync(tourId, touristId)
            ?? throw new NotFoundException("You have not reviewed this tour.");

        _reviewPolicy.Edit(access, review, tour, executions, new Rating(dto.Rating), dto.Comment, ToImages(dto), now);
        await _unitOfWork.SaveChangesAsync();
    }

    private async Task<Tour> GetTourAsync(Guid tourId)
    {
        return await _tourRepository.GetByIdAsync(tourId)
            ?? throw new NotFoundException($"Tour {tourId} does not exist.");
    }

    private async Task<TourAccess> GetAccessAsync(Guid touristId, Guid tourId)
    {
        return TourAccessTranslation.ToTourAccess(await _paymentApi.GetTourAccessAsync(touristId, tourId));
    }

    private static List<ReviewImage> ToImages(ReviewInputDto dto)
    {
        return dto.Images.Select(address => new ReviewImage(address)).ToList();
    }
}
