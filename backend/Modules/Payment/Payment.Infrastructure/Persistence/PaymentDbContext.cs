using Microsoft.EntityFrameworkCore;
using Npgsql;
using Payment.Application;
using Payment.Domain.BundlePurchases;
using Payment.Domain.Bundles;
using Payment.Domain.Coupons;
using Payment.Domain.PartnerCampaigns;
using Payment.Domain.PartnerCollections;
using Payment.Domain.PartnerSales;
using Payment.Domain.Products;
using Payment.Domain.Sales;
using Payment.Domain.SubscriptionPayouts;
using Payment.Domain.Subscriptions;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.TourPurchases;
using Payment.Domain.Trials;
using Payment.Domain.Wallets;
using Payment.Infrastructure.Persistence.BundlePurchases;
using Payment.Infrastructure.Persistence.Bundles;
using Payment.Infrastructure.Persistence.PartnerCampaigns;
using Payment.Infrastructure.Persistence.PartnerCollections;
using Payment.Infrastructure.Persistence.PartnerSales;
using Payment.Infrastructure.Persistence.Products;
using Payment.Infrastructure.Persistence.Sales;
using Payment.Infrastructure.Persistence.SubscriptionPayouts;
using Payment.Infrastructure.Persistence.Subscriptions;
using Payment.Infrastructure.Persistence.ShoppingCarts;
using Payment.Infrastructure.Persistence.TourPurchases;
using Payment.Infrastructure.Persistence.Trials;
using Payment.Domain.GiftCards;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Infrastructure.Persistence.Wallets;
using Shared.Domain.Exceptions;

namespace Payment.Infrastructure.Persistence;

internal sealed class PaymentDbContext : DbContext, IUnitOfWork
{
    private const string ConcurrentWalletChangeMessage = "The wallet changed while you were editing it. Refresh and try again.";
    private const string ConcurrentSubscriptionChangeMessage = "Your subscription changed in the meantime. Refresh and try again.";

    public PaymentDbContext(DbContextOptions<PaymentDbContext> options) : base(options) { }

    public DbSet<Wallet> Wallets => Set<Wallet>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<PartnerCampaign> PartnerCampaigns => Set<PartnerCampaign>();
    public DbSet<PartnerCollection> PartnerCollections => Set<PartnerCollection>();
    public DbSet<PartnerSale> PartnerSales => Set<PartnerSale>();
    public DbSet<Bundle> Bundles => Set<Bundle>();
    public DbSet<BundlePurchase> BundlePurchases => Set<BundlePurchase>();
    public DbSet<ShoppingCart> ShoppingCarts => Set<ShoppingCart>();
    public DbSet<TourPurchaseToken> TourPurchaseTokens => Set<TourPurchaseToken>();
    public DbSet<GiftCard> GiftCards => Set<GiftCard>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<Trial> Trials => Set<Trial>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPrices> SubscriptionPrices => Set<SubscriptionPrices>();
    public DbSet<SubscriptionPayout> SubscriptionPayouts => Set<SubscriptionPayout>();

    async Task<int> IUnitOfWork.SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            if (exception.Entries.Any(entry => entry.Entity is Product))
            {
                throw new DomainException("A campaign changed for a selected tour. Refresh and try again.");
            }

            if (exception.Entries.Any(entry => entry.Entity is Bundle))
            {
                throw new DomainException("The bundle changed. Refresh and try again.");
            }

            if (exception.Entries.Any(entry => entry.Entity is PartnerCollection))
            {
                throw new DomainException("The collection changed. Refresh and try again.");
            }

            if (exception.Entries.Any(entry => entry.Entity is SubscriptionPrices))
            {
                throw new DomainException("The prices changed in the meantime. Refresh and try again.");
            }

            if (exception.Entries.Any(entry => entry.Entity is Subscription or SubscriptionPeriod))
            {
                throw new DomainException(ConcurrentSubscriptionChangeMessage);
            }

            throw new DomainException(exception.Entries.Any(entry => entry.Entity is ShoppingCart or OrderItem)
                ? "The cart changed. Refresh and try again."
                : ConcurrentWalletChangeMessage);
        }
        catch (DbUpdateException exception) when (GetConstraintName(exception) == "IX_Products_TourId_BundleId")
        {
            var product = GetPendingProduct();
            if (product is null || product.BundleId is not null)
            {
                throw new DomainException("A product already exists for this offer.");
            }
            return await AcceptMatchingProductAsync(product, cancellationToken);
        }
        catch (DbUpdateException exception) when (ConstraintMessage(exception) is not null)
        {
            throw new DomainException(ConstraintMessage(exception)!);
        }
    }

    private static string? GetConstraintName(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            SchemaName: "payment"
        } postgres ? postgres.ConstraintName : null;
    }

    private static string? ConstraintMessage(DbUpdateException exception)
    {
        return GetConstraintName(exception) switch
        {
            "IX_Wallets_UserId" => ConcurrentWalletChangeMessage,
            "IX_ShoppingCarts_UserId" => "The cart changed. Refresh and try again.",
            "PK_OrderItems" => "The product is already in the cart.",
            "IX_BundlePurchases_BuyerId_BundleId" => "You already own this bundle.",
            "IX_TourPurchaseTokens_BuyerId_TourId" => "You already own this tour.",
            "IX_PartnerSales_PurchaseTokenId" or "IX_WalletTransactions_PartnerSaleId" => "You already own this tour.",
            "IX_Trials_BuyerId_TourId" => "You have already tried this tour.",
            "IX_PartnerCollections_PublicCode" => "The collection link could not be created. Try again.",
            "IX_Subscriptions_BuyerId" => ConcurrentSubscriptionChangeMessage,
            "IX_SubscriptionPayouts_SubscriptionId_PeriodStartsAt" => "This period was already paid out.",
            _ => null
        };
    }

    private Product? GetPendingProduct()
    {
        var changes = ChangeTracker.Entries()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();
        return changes.Count == 1 && changes[0].State == EntityState.Added
            ? changes[0].Entity as Product
            : null;
    }

    private async Task<int> AcceptMatchingProductAsync(
        Product product, CancellationToken cancellationToken)
    {
        var savedProduct = await Products.AsNoTracking()
            .SingleAsync(saved => saved.BundleId == null && saved.TourId == product.TourId, cancellationToken);
        Entry(product).State = EntityState.Detached;
        savedProduct.EnsureSameOffer(product.Name, product.AuthorId, product.PriceInEc);
        return 0;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.HasDefaultSchema("payment");
        builder.ConfigureWallets();
        builder.ConfigureProducts();
        builder.ConfigurePartnerCampaigns();
        builder.ConfigurePartnerCollections();
        builder.ConfigurePartnerSales();
        builder.ConfigureBundles();
        builder.ConfigureBundlePurchases();
        builder.ConfigureShoppingCarts();
        builder.ConfigureTourPurchaseTokens();
        builder.ConfigureGiftCards();
        builder.ConfigureCoupons();
        builder.ConfigureTrials();
        builder.ConfigureSales();
        builder.ConfigureSubscriptions();
        builder.ConfigureSubscriptionPrices();
        builder.ConfigureSubscriptionPayouts();
    }
}
