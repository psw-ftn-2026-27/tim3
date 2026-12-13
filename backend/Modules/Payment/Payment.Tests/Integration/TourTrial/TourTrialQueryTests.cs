using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Payment.Contracts;
using Payment.Tests.Integration.Seeds;
using Xunit;

namespace Payment.Tests.Integration.TourTrial;

public class TourTrialQueryTests : BaseIntegrationTest
{
    public TourTrialQueryTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task Trial_started_before_the_author_withdrew_the_offer_keeps_its_free_parts()
    {
        var trial = TrialSeed.BuyerActiveTrialOfCityWalkWithoutOffer;
        using var scope = Factory.Services.CreateScope();
        var paymentApi = scope.ServiceProvider.GetRequiredService<IPaymentApi>();

        var access = await paymentApi.GetTourAccessAsync(trial.BuyerId, trial.TourId);

        access.Should().Be(BuyerTourAccess.Trial(trial.FreeParts));
    }
}
