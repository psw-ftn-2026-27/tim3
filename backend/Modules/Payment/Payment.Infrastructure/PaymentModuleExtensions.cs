using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Payment.Application;
using Payment.Application.AdminWallet;
using Payment.Application.BundleAuthoring;
using Payment.Application.BundleCatalog;
using Payment.Application.BundlePurchases;
using Payment.Application.BundlePurchasing;
using Payment.Application.Bundles;
using Payment.Application.CouponAuthoring;
using Payment.Application.Coupons;
using Payment.Application.GiftCardPurchasing;
using Payment.Application.GiftCardReceiving;
using Payment.Application.GiftCards;
using Payment.Application.OwnWallet;
using Payment.Application.Products;
using Payment.Application.CartGiftCard;
using Payment.Application.ShoppingCart;
using Payment.Application.TourOffering;
using Payment.Application.TourTrial;
using Payment.Application.TrialAnalytics;
using Payment.Application.Trials;
using Payment.Application.Wallets;
using Payment.Contracts;
using Payment.Domain.Coupons;
using Payment.Domain.ShoppingCarts;
using Payment.Domain.Trials;
using Payment.Infrastructure.Exploration;
using Payment.Infrastructure.Persistence;
using Payment.Infrastructure.Persistence.BundlePurchases;
using Payment.Infrastructure.Persistence.Bundles;
using Payment.Infrastructure.Persistence.Coupons;
using Payment.Infrastructure.Persistence.Products;
using Payment.Infrastructure.Persistence.ShoppingCarts;
using Payment.Infrastructure.Persistence.TourPurchases;
using Payment.Infrastructure.Persistence.Trials;
using Payment.Infrastructure.Persistence.GiftCards;
using Payment.Infrastructure.Persistence.Wallets;
using Shared.Infrastructure;

namespace Payment.Infrastructure;

public static class PaymentModuleExtensions
{
    public static IServiceCollection AddPaymentModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddModuleDbContext<PaymentDbContext>(configuration, "payment");
        services.AddHostedService<PaymentModuleInitializer>();
        services.AddAutoMapper(mapper => mapper.AddProfile<PaymentMapperProfile>());

        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<PaymentDbContext>());
        services.AddScoped<IWalletRepository, WalletRepository>();
        services.AddScoped<IWalletReadRepository, WalletReadRepository>();
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductReadRepository, ProductReadRepository>();
        services.AddScoped<TourOfferingService>();
        services.AddScoped<TourOfferingQueries>();
        services.AddScoped<IBundleRepository, BundleRepository>();
        services.AddScoped<IBundlePurchaseRepository, BundlePurchaseRepository>();
        services.AddScoped<IBundlePurchaseReadRepository, BundlePurchaseReadRepository>();
        services.AddScoped<IBundleReadRepository, BundleReadRepository>();
        services.AddScoped<BundleAuthoringService>();
        services.AddScoped<BundleAuthoringQueries>();
        services.AddScoped<BundleCatalogQueries>();
        services.AddScoped<BundlePurchasingQueries>();
        services.AddScoped<IShoppingCartRepository, ShoppingCartRepository>();
        services.AddScoped<ITourPurchaseTokenRepository, TourPurchaseTokenRepository>();
        services.AddScoped<CouponAllocation>();
        services.AddScoped<CartPricing>();
        services.AddScoped<CartPurchasing>();
        services.AddScoped<ShoppingCartService>();
        services.AddScoped<CartContentsReader>();
        services.AddScoped<ShoppingCartQueries>();
        services.AddScoped<ITourAvailability, TourAvailability>();
        services.AddScoped<ShoppingCartCheckoutService>();
        services.AddScoped<CartGiftCardService>();
        services.AddScoped<CartGiftCardQueries>();
        services.AddScoped<IPaymentApi, PaymentApi>();
        services.AddScoped<OwnWalletQueries>();
        services.AddScoped<AdminWalletService>();
        services.AddScoped<AdminWalletQueries>();
        services.AddScoped<IGiftCardRepository, GiftCardRepository>();
        services.AddScoped<IGiftCardReadRepository, GiftCardReadRepository>();
        services.AddScoped<GiftCardPurchasingService>();
        services.AddScoped<GiftCardPurchasingQueries>();
        services.AddScoped<GiftCardReceivingQueries>();
        services.AddScoped<ICouponRepository, CouponRepository>();
        services.AddScoped<ICouponReadRepository, CouponReadRepository>();
        services.AddScoped<CouponIssuing>();
        services.AddScoped<CouponAuthoringService>();
        services.AddScoped<CouponAuthoringQueries>();
        services.AddScoped<ITrialRepository, TrialRepository>();
        services.AddScoped<TrialStart>();
        services.AddScoped<TourTrialService>();
        services.AddScoped<TourTrialQueries>();
        services.AddScoped<TrialConversionStats>();
        services.AddScoped<TrialAnalyticsQueries>();

        return services;
    }
}
