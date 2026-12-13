using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Payment.Application;
using Payment.Domain.BundlePurchases;
using Payment.Domain.TourPurchases;
using Payment.Infrastructure.Persistence;
using Payment.Tests.Integration.Seeds;
using Shared.Domain.Exceptions;
using Shared.Tests;
using Xunit;

namespace Payment.Tests.Integration.Persistence;

// Exercise PostgreSQL and the unit of work directly. HTTP rejects these duplicates
// before persistence unless requests race, so HTTP alone cannot guarantee either constraint is hit.
public sealed class PurchaseConstraintsTests : BaseIntegrationTest
{
    public PurchaseConstraintsTests(PaymentApiFactory factory) : base(factory) { }

    [Fact]
    public async Task A_duplicate_order_item_is_rejected_by_the_unit_of_work()
    {
        using var context = Factory.CreateContext<PaymentDbContext>();
        var cart = await context.ShoppingCarts.SingleAsync(row => row.Id == ShoppingCartSeed.ExplorerCart.Id);
        var item = cart.Items.Single();

        // Reinsert just the existing item without changing the parent cart's revision.
        context.Entry(item).State = EntityState.Added;
        Func<Task> save = () => ((IUnitOfWork)context).SaveChangesAsync();

        await save.Should().ThrowExactlyAsync<DomainException>();
    }

    [Fact]
    public async Task A_second_token_for_the_same_buyer_and_tour_is_rejected_by_the_unit_of_work()
    {
        var existing = TourPurchaseTokenSeed.ExplorerMuseumWalk;
        using var context = Factory.CreateContext<PaymentDbContext>();
        context.TourPurchaseTokens.Add(new TourPurchaseToken(existing.BuyerId, existing.TourId, existing.PurchasedAt));
        Func<Task> save = () => ((IUnitOfWork)context).SaveChangesAsync();

        await save.Should().ThrowExactlyAsync<DomainException>();
    }
    [Fact]
    public async Task A_duplicate_bundle_purchase_rolls_back_the_payment_unit_of_work()
    {
        var existing = BundleCheckoutSeed.PriorPurchase;
        Factory.Reseed<PaymentDbContext>([.. PaymentSeed.All, existing]);
        using var context = Factory.CreateContext<PaymentDbContext>();
        var wallet = await context.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == existing.BuyerId);
        var balanceBefore = wallet.Balance;
        var transactionCountBefore = wallet.Transactions.Count;
        wallet.Deposit(7, WellKnownUsers.Administrator, existing.PurchasedAt);
        context.BundlePurchases.Add(new BundlePurchase(existing.BuyerId, existing.BundleId, 0, existing.PurchasedAt, null));
        Func<Task> save = () => ((IUnitOfWork)context).SaveChangesAsync();

        await save.Should().ThrowExactlyAsync<DomainException>().WithMessage("*already own this bundle*");

        using var observed = Factory.CreateContext<PaymentDbContext>();
        var saved = await observed.Wallets.Include(row => row.Transactions).SingleAsync(row => row.UserId == existing.BuyerId);
        saved.Balance.Should().Be(balanceBefore);
        saved.Transactions.Should().HaveCount(transactionCountBefore);
        (await observed.BundlePurchases.Where(row => row.BuyerId == existing.BuyerId).ToListAsync())
            .Should().ContainSingle().Which.Id.Should().Be(existing.Id);
    }
}
