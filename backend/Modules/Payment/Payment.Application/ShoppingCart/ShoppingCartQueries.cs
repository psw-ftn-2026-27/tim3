using Payment.Application.Coupons;
using Payment.Application.GiftCards;
using Payment.Application.Products;
using Payment.Application.Subscriptions;
using Payment.Domain.Coupons;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Application.ShoppingCart;

public sealed class ShoppingCartQueries
{
    private readonly IShoppingCartRepository _carts;
    private readonly ICouponRepository _coupons;
    private readonly IGiftCardRepository _giftCards;
    private readonly IProductReadRepository _products;
    private readonly CartContentsReader _contents;
    private readonly CartPricing _pricing;
    private readonly ISubscriptionRepository _subscriptions;

    public ShoppingCartQueries(
        IShoppingCartRepository carts,
        ICouponRepository coupons,
        IGiftCardRepository giftCards,
        IProductReadRepository products,
        CartContentsReader contents,
        CartPricing pricing,
        ISubscriptionRepository subscriptions)
    {
        _carts = carts;
        _coupons = coupons;
        _giftCards = giftCards;
        _products = products;
        _contents = contents;
        _pricing = pricing;
        _subscriptions = subscriptions;
    }

    // Ownership, coupons and the chosen gift card determine the current quote, never a stored price.
    public async Task<ShoppingCartDto> GetMyCartAsync(Guid userId)
    {
        var cart = await _carts.GetByUserIdAsync(userId);
        if (cart is null)
        {
            return new ShoppingCartDto([], [], null, 0, 0, 0, 0, new CartConfirmationDto(null, 0, []), 0);
        }

        var coupons = await _coupons.GetByIdsAsync(cart.CouponIds);
        var giftCard = cart.GiftCardId is null ? null : await _giftCards.GetByIdAsync(cart.GiftCardId.Value);
        var usedCouponIds = await _contents.GetUsedCouponIdsAsync(userId);
        var contents = await _contents.ReadAsync(userId, cart.Items.Select(item => item.BundleId));
        var now = DateTime.UtcNow;
        var subscription = await _subscriptions.GetByBuyerIdAsync(userId);
        var price = _pricing.Price(
            cart, coupons, usedCouponIds, giftCard, now, contents, subscription?.CartDiscountPercentAt(now) ?? 0);
        return ToDto(cart, coupons, price, contents);
    }

    public async Task<ProductForCartDto> GetProductForCartAsync(Guid tourId)
    {
        return await _products.GetProductForCartAsync(tourId)
            ?? throw new NotFoundException("The tour has no product on offer.");
    }

    private static ShoppingCartDto ToDto(Cart cart, List<Coupon> coupons, CartPrice price, CartContents contents)
    {
        var items = cart.Items.OrderBy(item => item.Sequence).Select(item =>
        {
            var personalized = price.PersonalizedPrices[item.ProductId];
            return new OrderItemDto(
                item.ProductId,
                item.TourId,
                item.Name,
                item.PriceInEc,
                personalized - price.DiscountOn(item.ProductId) - price.SubscriptionDiscountOn(item.ProductId),
                item.BundleId,
                item.PriceInEc - personalized,
                personalized,
                price.GiftCardOn(item.ProductId),
                item.BundleId is null
                    ? []
                    : contents.ToursFor(item).Select(tour =>
                        new CartTourDto(tour.TourId, tour.Name, tour.PriceInEc, contents.OwnsTour(tour.TourId))).ToList(),
                price.SubscriptionDiscountOn(item.ProductId));
        }).ToList();
        var confirmation = price.Confirmation(cart, contents);
        var confirmationDto = new CartConfirmationDto(confirmation.AppliedGiftCardId, confirmation.UnusedGiftCardInEc,
            confirmation.Items.Select(item => new CartConfirmationLineDto(item.ProductId, item.PriceInEc,
                item.OwnershipDiscountInEc, item.CouponId, item.CouponDiscountInEc, item.SubscriptionDiscountInEc, item.GiftCardInEc,
                item.TourIdsToAcquire)).ToArray());
        return new ShoppingCartDto(
            items,
            ToCouponDtos(cart, coupons, price),
            ToGiftCardDto(price.GiftCard),
            cart.TotalInEc,
            price.TotalAfterDiscountsInEc,
            price.TotalFromWalletInEc,
            items.Sum(item => (long)item.OwnershipDiscountInEc),
            confirmationDto,
            items.Sum(item => (long)item.SubscriptionDiscountInEc));
    }

    private static List<CartCouponDto> ToCouponDtos(Cart cart, List<Coupon> coupons, CartPrice price)
    {
        return price.Coupons.Coupons.Select(result =>
        {
            var item = cart.Items.SingleOrDefault(item => item.ProductId == result.ProductId);
            return new CartCouponDto(
                result.CouponId,
                coupons.Single(coupon => coupon.Id == result.CouponId).Code.Value,
                item is not null,
                item?.TourId,
                item?.Name,
                result.DiscountInEc,
                result.Reason,
                result.ProductId);
        }).ToList();
    }

    private static CartGiftCardDto? ToGiftCardDto(PricedGiftCard? giftCard)
    {
        return giftCard is null
            ? null
            : new CartGiftCardDto(giftCard.GiftCardId, giftCard.AmountInEc, giftCard.IsApplied,
                giftCard.AppliedInEc, giftCard.UnusedInEc, giftCard.Reason);
    }
}
