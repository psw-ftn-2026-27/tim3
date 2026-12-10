using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Payment.Application.ShoppingCart;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Tests;
using Xunit;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Tests.Integration.ShoppingCart;

public class BundleCartCommandTests : BaseIntegrationTest
{
    private const string ProductUrl = "/api/payment/cart/items/products";

    public BundleCartCommandTests(PaymentApiFactory factory) : base(factory)
    {
        Factory.Reseed<DbContext>(CheckoutTourSeed.All);
    }

    [Fact]
    public async Task An_explorer_can_add_an_available_bundle_as_one_cart_item()
    {
        Prepare(null);
        using var client = Factory.CreateClientFor(WellKnownUsers.FourthExplorer, "explorer");
        var offer = BundleSeed.CityAndMuseumOffer;

        var response = await client.PostAsync($"{ProductUrl}/{offer.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var saved = await context.ShoppingCarts.SingleAsync(cart => cart.UserId == WellKnownUsers.FourthExplorer);
        var item = saved.Items.Should().ContainSingle().Which;
        item.ProductId.Should().Be(offer.Id);
        item.BundleId.Should().Be(offer.BundleId);
        item.TourId.Should().BeNull();
    }

    [Fact]
    public async Task Adding_a_bundle_with_an_unowned_tour_already_in_the_cart_reports_the_conflict()
    {
        var cart = BundleCheckoutSeed.WithSingleTour;
        Prepare(cart);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsync($"{ProductUrl}/{BundleSeed.CityAndMuseumOffer.Id}", null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        error!.Title.Should().Contain(ProductSeed.CityWalk.Name);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEquivalentTo(cart.Items);
    }

    [Fact]
    public async Task Removing_a_bundle_removes_the_whole_item()
    {
        var cart = BundleCheckoutSeed.Funded;
        Prepare(cart);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.DeleteAsync($"{ProductUrl}/{BundleSeed.CityAndMuseumOffer.Id}");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task A_coupon_used_to_purchase_a_bundle_cannot_be_entered_on_a_tour()
    {
        var cart = BundleCheckoutSeed.WithSingleTour;
        Prepare(cart, BundleCheckoutSeed.PriorPurchase);
        using var client = Factory.CreateClientFor(cart.UserId, "explorer");

        var response = await client.PostAsJsonAsync("/api/payment/cart/coupons",
            new EnterCouponDto(CouponSeed.AuthorGeneralCoupon.Code.Value));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var error = await response.Content.ReadFromJsonAsync<ProblemDetails>(JsonOptions);
        error!.Title.Should().Contain("already used");
        using var context = Factory.CreateContext<PaymentDbContext>();
        (await context.ShoppingCarts.SingleAsync(row => row.Id == cart.Id)).CouponIds.Should().BeEmpty();
    }

    [Theory]
    [InlineData("POST", null, HttpStatusCode.Unauthorized)]
    [InlineData("DELETE", null, HttpStatusCode.Unauthorized)]
    [InlineData("POST", "administrator", HttpStatusCode.Forbidden)]
    [InlineData("DELETE", "administrator", HttpStatusCode.Forbidden)]
    public async Task Only_authenticated_explorers_can_change_bundle_items(string method, string? role, HttpStatusCode expected)
    {
        using var client = role is null ? Factory.CreateClient() : Factory.CreateClientFor(WellKnownUsers.Administrator, role);
        using var request = new HttpRequestMessage(new HttpMethod(method), $"{ProductUrl}/{BundleSeed.CityAndMuseumOffer.Id}");

        var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(expected);
    }

    private void Prepare(Cart? cart, params object[] extra)
    {
        Factory.Reseed<PaymentDbContext>([
            .. PaymentSeed.All.Where(entity => entity is not Cart),
            .. BundleSeed.All, .. BundleSeed.Offers, .. (cart is null ? Array.Empty<Cart>() : [cart]), .. extra]);
    }
}
