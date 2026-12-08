using Microsoft.EntityFrameworkCore;                   // عشان Include وThenInclude وSumAsync
using Restaurant.Application.Common;                   // عشان Result
using Restaurant.Application.DTOs;                     // عشان CartDto وCartItemDto
using Restaurant.Application.Interfaces.Repositories;  // عشان IUnitOfWork
using Restaurant.Application.Interfaces.Services;      // عشان ICartService
using Restaurant.Domain.Entities;                      // عشان Cart وCartItem

namespace Restaurant.Application.Services;

public class CartService : ICartService
{
    private const int MaxQuantityPerItem = 20; // أقصى كمية من نفس الصنف في الطلب الواحد

    private readonly IUnitOfWork _uow;

    public CartService(IUnitOfWork uow) => _uow = uow;

    // بتجيب السلة مع عناصرها وأصنافها. من غير AsNoTracking لأننا هنعدّل عليها
    private async Task<Cart?> FindCartAsync(string userId)
        => await _uow.Carts.Query()
            .Include(c => c.Items)
            .ThenInclude(i => i.MenuItem)
            .FirstOrDefaultAsync(c => c.UserId == userId);

    // بتجيب السلة، ولو مش موجودة بتجهز واحدة جديدة
    private async Task<Cart> GetOrCreateCartAsync(string userId)
    {
        var cart = await FindCartAsync(userId);
        if (cart is not null) return cart;

        cart = new Cart { UserId = userId };
        await _uow.Carts.AddAsync(cart);

        return cart;
    }

    // بتحوّل السلة لـ DTO
    private static CartDto ToDto(Cart cart) => new()
    {
        Id = cart.Id,
        Items = cart.Items
            .Where(i => !i.IsDeleted)
            .OrderBy(i => i.CreatedAt)
            .Select(i => new CartItemDto
            {
                Id = i.Id,
                MenuItemId = i.MenuItemId,
                Name = i.MenuItem.Name,
                ImageUrl = i.MenuItem.ImageUrl,
                UnitPrice = i.MenuItem.Price,
                Quantity = i.Quantity
            })
            .ToList()
    };

    public async Task<CartDto> GetCartAsync(string userId)
    {
        var cart = await FindCartAsync(userId);

        return cart is null ? new CartDto() : ToDto(cart);
    }

    public async Task<Result<CartDto>> AddItemAsync(
        string userId,
        int menuItemId,
        int quantity)
    {
        // منع الكميات غير الصالحة أو الضخمة قبل أي عملية جمع
        if (quantity < 1 || quantity > MaxQuantityPerItem)
            return Result<CartDto>.Failure(
                $"Choose a quantity between 1 and {MaxQuantityPerItem}.");

        var menuItem = await _uow.MenuItems.GetByIdAsync(menuItemId);

        if (menuItem is null)
            return Result<CartDto>.Failure("Menu item not found.");

        if (!menuItem.IsAvailable)
            return Result<CartDto>.Failure("This item is currently unavailable.");

        var cart = await GetOrCreateCartAsync(userId);

        var existing = cart.Items.FirstOrDefault(
            i => i.MenuItemId == menuItemId);

        var newQuantity = (existing?.Quantity ?? 0) + quantity;

        if (newQuantity > MaxQuantityPerItem)
            return Result<CartDto>.Failure(
                $"You can order up to {MaxQuantityPerItem} of the same item.");

        if (existing is null)
        {
            cart.Items.Add(new CartItem
            {
                MenuItemId = menuItem.Id,
                MenuItem = menuItem,
                Quantity = newQuantity
            });
        }
        else
        {
            existing.Quantity = newQuantity;
        }

        await _uow.SaveChangesAsync();

        return Result<CartDto>.Success(ToDto(cart));
    }

    public async Task<Result<CartDto>> UpdateQuantityAsync(
        string userId,
        int cartItemId,
        int quantity)
    {
        var cart = await FindCartAsync(userId);

        var item = cart?.Items.FirstOrDefault(
            i => i.Id == cartItemId);

        if (cart is null || item is null)
            return Result<CartDto>.Failure("Cart item not found.");

        if (quantity < 1)
        {
            _uow.CartItems.Remove(item);
        }
        else
        {
            if (quantity > MaxQuantityPerItem)
                return Result<CartDto>.Failure(
                    $"You can order up to {MaxQuantityPerItem} of the same item.");

            item.Quantity = quantity;
        }

        await _uow.SaveChangesAsync();

        return Result<CartDto>.Success(ToDto(cart));
    }

    public async Task<Result<CartDto>> RemoveItemAsync(
        string userId,
        int cartItemId)
    {
        var cart = await FindCartAsync(userId);

        var item = cart?.Items.FirstOrDefault(
            i => i.Id == cartItemId);

        if (cart is null || item is null)
            return Result<CartDto>.Failure("Cart item not found.");

        _uow.CartItems.Remove(item);

        await _uow.SaveChangesAsync();

        return Result<CartDto>.Success(ToDto(cart));
    }

    public async Task<Result> ClearAsync(string userId)
    {
        var cart = await FindCartAsync(userId);

        if (cart is null)
            return Result.Success();

        foreach (var item in cart.Items.ToList())
            _uow.CartItems.Remove(item);

        await _uow.SaveChangesAsync();

        return Result.Success();
    }

    public async Task<int> GetItemsCountAsync(string userId)
    {
        var total = await _uow.CartItems.Query()
            .Where(i => i.Cart.UserId == userId)
            .SumAsync(i => (int?)i.Quantity);

        return total ?? 0;
    }

    public async Task MergeGuestCartAsync(
        string guestId,
        string userId)
    {
        if (guestId == userId)
            return;

        var guestCart = await FindCartAsync(guestId);

        if (guestCart is null)
            return;

        var guestItems = guestCart.Items.ToList();

        if (guestItems.Count > 0)
        {
            var userCart = await GetOrCreateCartAsync(userId);

            foreach (var guestItem in guestItems)
            {
                var existing = userCart.Items.FirstOrDefault(
                    i => i.MenuItemId == guestItem.MenuItemId);

                if (existing is null)
                {
                    userCart.Items.Add(new CartItem
                    {
                        MenuItemId = guestItem.MenuItemId,
                        MenuItem = guestItem.MenuItem,
                        Quantity = Math.Min(
                            guestItem.Quantity,
                            MaxQuantityPerItem)
                    });
                }
                else
                {
                    existing.Quantity = Math.Min(
                        existing.Quantity + guestItem.Quantity,
                        MaxQuantityPerItem);
                }

                _uow.CartItems.Remove(guestItem);
            }
        }

        _uow.Carts.Remove(guestCart);

        await _uow.SaveChangesAsync();
    }
}