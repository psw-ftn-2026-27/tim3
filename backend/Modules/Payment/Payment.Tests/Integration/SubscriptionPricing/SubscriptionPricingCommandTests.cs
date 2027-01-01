using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application.SubscriptionPricing;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.SubscriptionPricing;

public sealed class SubscriptionPricingCommandTests : BaseIntegrationTest
{
    private const string PricesUrl = "/api/payment/subscription-prices";

    public SubscriptionPricingCommandTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task An_administrator_saves_new_prices()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(PricesUrl, new SubscriptionPricesDto(70, 200));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var prices = await context.SubscriptionPrices.SingleAsync();
        (prices.RareInEc, prices.EpicInEc).Should().Be((70, 200));
    }

    [Fact]
    public async Task Prices_where_rare_costs_as_much_as_epic_are_refused_and_the_old_ones_stay()
    {
        using var client = Factory.CreateClientFor(WellKnownUsers.Administrator, "administrator");

        var response = await client.PutAsJsonAsync(PricesUrl, new SubscriptionPricesDto(150, 150));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var prices = await context.SubscriptionPrices.SingleAsync();
        (prices.RareInEc, prices.EpicInEc).Should().Be((SubscriptionPricesSeed.Current.RareInEc, SubscriptionPricesSeed.Current.EpicInEc));
    }

    [Theory]
    [InlineData(null, HttpStatusCode.Unauthorized)]
    [InlineData("explorer", HttpStatusCode.Forbidden)]
    public async Task Only_an_administrator_can_change_the_prices(string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Explorer, role);

        var response = await client.PutAsJsonAsync(PricesUrl, new SubscriptionPricesDto(70, 200));

        response.StatusCode.Should().Be(expected);
    }
}
