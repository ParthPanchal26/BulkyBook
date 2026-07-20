using BulkyBook.Business.Services.IServices;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Security.Claims;

namespace BulkyBookWeb.Areas.Identity.Controllers
{
    [Area("Identity")]
    public class AccountController : Controller
    {

        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IShoppingCartService _shoppingCartService;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            RoleManager<IdentityRole> roleManager,
            IShoppingCartService shoppingCartService
            )
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _roleManager = roleManager;
            _shoppingCartService = shoppingCartService;
        }

        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Login")]
        public async Task<IActionResult> LoginPOST(LoginViewModel model, string? returnUrl = null)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _signInManager.PasswordSignInAsync(model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", "Your account has been locked! Contact to admin for help");
                return View(model);
            }

            if (!result.Succeeded)
            {
                ModelState.AddModelError("", "Invalid credentials");
                return View(model);
            }

            //var user = await _userManager.FindByEmailAsync(model.Email);

            //if (user != null)
            //{
            //    var count = await _shoppingCartService.GetCartCountAsync(user.Id);
            //    HttpContext.Session.SetInt32(SD.SessionCart, count);
            //}

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            if (User.IsInRole(SD.RoleAdmin) || User.IsInRole(SD.RoleEmployee))
            {
                return RedirectToAction("Index", "Dashboard", new { Area = "Admin" });
            }

            return RedirectToAction("Index", "Home", new { Area = "Customer" });

        }

        public IActionResult Register(string? returnUrl = null)
        {

            var model = new RegisterViewModel
            {
                RoleList = new List<SelectListItem>
                {
                    new SelectListItem{Text = SD.RoleCustomer, Value = SD.RoleCustomer},
                    new SelectListItem{Text = SD.RoleEmployee, Value = SD.RoleEmployee},
                    new SelectListItem{Text = SD.RoleAdmin, Value = SD.RoleAdmin}
                }
            };

            ViewData["ReturnUrl"] = returnUrl;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Register")]
        public async Task<IActionResult> RegisterPOST(RegisterViewModel model, string? returnUrl = null)
        {
            if (!await _roleManager.RoleExistsAsync(SD.RoleCustomer))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleCustomer));

            if (!await _roleManager.RoleExistsAsync(SD.RoleAdmin))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleAdmin));

            if (!await _roleManager.RoleExistsAsync(SD.RoleEmployee))
                await _roleManager.CreateAsync(new IdentityRole(SD.RoleEmployee));

            if (!ModelState.IsValid)
                return View(model);

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                Name = model.Name,
                PhoneNumber = model.PhoneNumber,
                StreetAddress = model.StreetAddress,
                City = model.City,
                State = model.State,
                PostalCode = model.PostalCode
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (!result.Succeeded)
            {
                foreach (var err in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, err.Description);
                }
            }

            if (!ModelState.IsValid)
                return View(model);

            if (string.IsNullOrEmpty(model.Role))
                await _userManager.AddToRoleAsync(user, SD.RoleCustomer);
            else
                await _userManager.AddToRoleAsync(user, model.Role);

            await _signInManager.SignInAsync(user, isPersistent: false);

            //HttpContext.Session.SetInt32(SD.SessionCart, 0);

            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home", new { area = "Customer" });

        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();

            HttpContext.Session.SetInt32(SD.SessionCart, 0);

            return RedirectToAction("Login", "Account", new { area = "Identity" });
        }
    }
}
