using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.Business.Services
{
    public class ShoppingCartService : IShoppingCartService
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public ShoppingCartService(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<ShoppingCart> AddToCartAsync(ShoppingCart cart)
        {
            var existingItem = await _applicationDbContext.ShoppingCarts.Include(u => u.Product)
                .FirstOrDefaultAsync(u => u.ApplicationUserId == cart.ApplicationUserId && u.ProductId == cart.ProductId);
            if (existingItem != null)
            {
                existingItem.Count += cart.Count;
                await _applicationDbContext.SaveChangesAsync();
                return existingItem;
            }
            else 
            { 
                await _applicationDbContext.ShoppingCarts.AddAsync(cart);
                await _applicationDbContext.SaveChangesAsync();
                return cart;
            }

        }

        public async Task ClearCartAsync(string userId)
        {
            var cartItems = await _applicationDbContext.ShoppingCarts.Where(c => c.ApplicationUserId == userId).ToListAsync();

            if (cartItems.Any())
            {
                _applicationDbContext.ShoppingCarts.RemoveRange(cartItems);
                await _applicationDbContext.SaveChangesAsync();
            }
        }

        public async Task<ShoppingCart?> GetCartByIdAsync(int cartId)
        {
            return await _applicationDbContext.ShoppingCarts.FirstOrDefaultAsync(c => c.Id == cartId);
        }

        public async Task<int> GetCartCountAsync(string userId)
        {
            return await _applicationDbContext.ShoppingCarts.Where(c => c.ApplicationUserId == userId).SumAsync(c => c.Count);
        }

        public async Task<IEnumerable<ShoppingCart>> GetUserCartItemsAsync(string userId)
        {
            return await _applicationDbContext.ShoppingCarts.Include(s => s.Product).Where(c => c.ApplicationUserId == userId).ToListAsync();
        }

        public async Task UpdateCartAsync(ShoppingCart cart)
        {
            if (cart.Count <= 0) _applicationDbContext.ShoppingCarts.Remove(cart);
            else _applicationDbContext.ShoppingCarts.Update(cart);

            await _applicationDbContext.SaveChangesAsync();
        }
    }
}
