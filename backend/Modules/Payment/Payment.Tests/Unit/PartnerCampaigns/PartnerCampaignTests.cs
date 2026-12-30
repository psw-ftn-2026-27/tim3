using FluentAssertions;
using Payment.Domain.PartnerCampaigns;
using Shared.Domain.Exceptions;
using Xunit;

namespace Payment.Tests.Unit.PartnerCampaigns;

public class PartnerCampaignTests
{
    private static readonly DateTime Now = new(2026, 12, 28, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now);

    [Theory]
    [InlineData(" ", true)]
    [InlineData("Winter tours", false)]
    public void A_campaign_requires_a_name_and_at_least_one_tour(string name, bool hasProducts)
    {
        Guid[] productIds = hasProducts ? [Guid.NewGuid()] : [];

        var create = () => new PartnerCampaign(Guid.NewGuid(), name,
            new CampaignPeriod(Today, Today), new CommissionRate(10), productIds, Now);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void A_campaign_cannot_end_before_it_starts()
    {
        var startsOn = Today;
        var endsOn = Today.AddDays(-1);

        var create = () => new CampaignPeriod(startsOn, endsOn);

        create.Should().Throw<DomainException>();
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(30, 59)]
    public void Commission_at_the_agreed_limits_is_valid(int percent, int expected)
    {
        var rate = new CommissionRate(percent);

        var commission = rate.CalculateInEc(199);

        commission.Should().Be(expected);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void Commission_outside_the_agreed_limits_is_rejected(int percent)
    {
        var create = () => new CommissionRate(percent);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Ending_an_active_campaign_keeps_its_planned_period_and_ends_its_validity_immediately()
    {
        var period = new CampaignPeriod(Today.AddDays(-1), Today.AddDays(2));
        var campaign = CampaignFor(period);

        campaign.EndEarly(Now);

        campaign.Period.Should().Be(period);
        campaign.EndedAt.Should().Be(Now);
        campaign.StatusAt(Now.AddTicks(-1)).Should().Be(PartnerCampaignStatus.Active);
        campaign.StatusAt(Now).Should().Be(PartnerCampaignStatus.Ended);
    }

    [Theory]
    [InlineData(1, 2)]
    [InlineData(-2, -1)]
    public void A_campaign_outside_its_planned_period_cannot_be_ended_early(int startOffset, int endOffset)
    {
        var campaign = CampaignFor(new CampaignPeriod(Today.AddDays(startOffset), Today.AddDays(endOffset)));

        var end = () => campaign.EndEarly(Now);

        end.Should().Throw<DomainException>();
        campaign.EndedAt.Should().BeNull();
    }

    private static PartnerCampaign CampaignFor(CampaignPeriod period)
    {
        return new PartnerCampaign(Guid.NewGuid(), "Winter tours", period, new CommissionRate(10), [Guid.NewGuid()], Now);
    }
}
