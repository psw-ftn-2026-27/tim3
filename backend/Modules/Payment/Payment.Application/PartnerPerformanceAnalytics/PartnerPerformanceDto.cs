using Shared.Domain;

namespace Payment.Application.PartnerPerformanceAnalytics;

public sealed record PartnerPerformanceDto(
    int SoldTourCount, long CommissionInEc, PageResult<PartnerCollectionPerformanceDto> Collections);

public sealed record PartnerCollectionPerformanceDto(
    Guid CollectionId, string Name, int SoldTourCount, long CommissionInEc);
