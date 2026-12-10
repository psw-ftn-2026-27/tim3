using Payment.Application.BundlePurchases;
using Payment.Application.Coupons;
using Payment.Application.Products;
using Payment.Domain.Coupons;
using Payment.Domain.Products;
using Payment.Domain.ShoppingCarts;
using Shared.Domain.Exceptions;
using Cart = Payment.Domain.ShoppingCarts.ShoppingCart;

namespace Payment.Application.ShoppingCart;

public sealed class ShoppingCartService
{
    private readonly IShoppingCartRepository _carts;
    private readonly IProductRepository _products;
    private readonly ICouponRepository _coupons;
    private readonly IBundlePurchaseRepository _purchases;
    private readonly ITourAvailability _availability;
    private readonly CartContentsReader _contents;
    private readonly CartPurchasing _cartPurchasing;
    private readonly IUnitOfWork _unitOfWork;

    public ShoppingCartService(
        IShoppingCartRepository carts,
        IProductRepository products,
        ICouponRepository coupons,
        IBundlePurchaseRepository purchases,
        ITourAvailability availability,
        CartContentsReader contents,
        CartPurchasing cartPurchasing,
        IUnitOfWork unitOfWork)
    {
        _carts = carts;
        _products = products;
        _coupons = coupons;
        _purchases = purchases;
        _availability = availability;
        _contents = contents;
        _cartPurchasing = cartPurchasing;
        _unitOfWork = unitOfWork;
    }

    public async Task AddToCartAsync(Guid userId, Guid tourId)
    {
        var product = await _products.GetByTourIdAsync(tourId)
            ?? throw new NotFoundException("The tour has no product on offer.");
        await AddProductAsync(userId, product);
    }

    public async Task AddProductToCartAsync(Guid userId, Guid productId)
    {
        var product = (await _products.GetByIdsAsync([productId])).SingleOrDefault()
            ?? throw new NotFoundException("The product is not on offer.");
        await AddProductAsync(userId, product);
    }

    private async Task AddProductAsync(Guid userId, Product product)
    {
        var existingCart = await _carts.GetByUserIdAsync(userId);
        var cart = existingCart ?? new Cart(userId);
        var contents = await _contents.ReadAsync(userId, cart.Items.Select(item => item.BundleId).Append(product.BundleId));
        var ids = product.BundleId is Guid bundleId
            ? contents.ToursForBundle(bundleId).Select(tour => tour.TourId)
            : [product.TourId];
        var available = await _availability.GetAvailableTourIdsAsync(ids.Distinct());
        HashSet<Guid> purchasedBundles = product.BundleId is not null
            ? (await _purchases.GetPurchasedBundleIdsAsync(userId)).ToHashSet()
            : [];

        _cartPurchasing.AddToCart(cart, product, contents, available, purchasedBundles);
        if (existingCart is null)
        {
            _carts.Add(cart);
        }

        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveFromCartAsync(Guid userId, Guid tourId)
    {
        var cart = await _carts.GetByUserIdAsync(userId)
            ?? throw new NotFoundException("The tour is not in the cart.");
        cart.RemoveItem(tourId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveProductFromCartAsync(Guid userId, Guid productId)
    {
        var cart = await _carts.GetByUserIdAsync(userId)
            ?? throw new NotFoundException("The product is not in the cart.");
        cart.RemoveItemByProductId(productId);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task EnterCouponAsync(Guid userId, EnterCouponDto dto)
    {
        var code = CouponCode.FromInput(dto.Code);
        var coupon = await _coupons.GetByCodeAsync(code)
            ?? throw new NotFoundException("The coupon does not exist.");
        var cart = await _carts.GetByUserIdAsync(userId)
            ?? throw new DomainException("The cart has no product this coupon applies to.");
        var usedCouponIds = await _contents.GetUsedCouponIdsAsync(userId);
        var contents = await _contents.ReadAsync(userId, cart.Items.Select(item => item.BundleId));

        _cartPurchasing.EnterCoupon(cart, coupon, usedCouponIds, DateOnly.FromDateTime(DateTime.UtcNow), contents);
        await _unitOfWork.SaveChangesAsync();
    }

    public async Task RemoveCouponAsync(Guid userId, Guid couponId)
    {
        var cart = await _carts.GetByUserIdAsync(userId)
            ?? throw new NotFoundException("The coupon is not in the cart.");
        cart.RemoveCoupon(couponId);
        await _unitOfWork.SaveChangesAsync();
    }
}
