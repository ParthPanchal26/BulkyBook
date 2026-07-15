using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BulkyBookWeb.Areas.Customer.Controllers
{
    [Area("Customer")]
    [Authorize]
    public class CartController : Controller
    {

        private readonly IShoppingCartService _shoppingCartService;
        private readonly IApplicationUserService _applicationUserService;

        public CartController(IShoppingCartService shoppingCartService, IApplicationUserService applicationUserService)
        {
            _shoppingCartService = shoppingCartService;
            _applicationUserService = applicationUserService;
        }

        public async Task<IActionResult> Index()
        {
            var claimsIdentity = (ClaimsIdentity)User.Identity;
            var userId = claimsIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            var cartItem = await _shoppingCartService.GetUserCartItemsAsync(userId);
            var user = await _applicationUserService.GetUserByIdAsync(userId);

            ShoppingCartViewModel shoppingCart = new()
            {
                ShoppingCartsList = cartItem,
                OrderHeader = new()
            };

            shoppingCart.OrderHeader.ApplicationUser = user;
            shoppingCart.OrderHeader.ApplicationUserId = userId;
            shoppingCart.OrderHeader.Name = user.Name;
            shoppingCart.OrderHeader.PhoneNumber = user.PhoneNumber;
            shoppingCart.OrderHeader.StreetAddress = user.StreetAddress;
            shoppingCart.OrderHeader.City = user.City;
            shoppingCart.OrderHeader.State = user.State;
            shoppingCart.OrderHeader.PostalCode = user.PostalCode;

            foreach (var cart in shoppingCart.ShoppingCartsList)
            {
                shoppingCart.OrderHeader.OrderTotal += (cart.Price * cart.Count);
            }

            return View(shoppingCart);
        }

        public async Task<IActionResult> AddQuantity(int cartId)
        {
            var cart = await _shoppingCartService.GetCartByIdAsync(cartId);
            if (cart != null)
            {
                cart.Count++;
                await _shoppingCartService.UpdateCartAsync(cart);
                TempData["success"] = "Cart updated";
            }

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> DecreaseQuantity(int cartId)
        {
            var cart = await _shoppingCartService.GetCartByIdAsync(cartId);
            if (cart != null)
            {
                cart.Count--;
                await _shoppingCartService.UpdateCartAsync(cart);
                TempData["success"] = "Cart updated";
            }

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> RemoveProduct(int cartId)
        {
            var cart = await _shoppingCartService.GetCartByIdAsync(cartId);
            if (cart != null)
            {
                cart.Count = 0;
                await _shoppingCartService.UpdateCartAsync(cart);
                TempData["success"] = "Cart updated";
            }

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> UpdateCart(int cartId, int count)
        {
            var cart = await _shoppingCartService.GetCartByIdAsync(cartId);
            if (cart != null)
            {
                if (count <= 0) cart.Count = 0;
                else
                {
                    if (count >= 1000) cart.Count = 1000;
                    else cart.Count = count;
                }
                await _shoppingCartService.UpdateCartAsync(cart);
                TempData["success"] = "Cart updated";
            }

            return Ok(new { sucess = true });
        }

    }
}
