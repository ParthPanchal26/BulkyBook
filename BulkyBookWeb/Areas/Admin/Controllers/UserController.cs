using BulkyBook.Business.Services.IServices;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BulkyBookWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class UserController : Controller
    {
        private readonly IApplicationUserService _applicationUserService;
        private readonly UserManager<ApplicationUser> _userManager;
        public UserController(IApplicationUserService applicationUserService, UserManager<ApplicationUser> userManager)
        {
            _applicationUserService = applicationUserService;
            _userManager = userManager;
        }

        public IActionResult Index()
        {
            return View();
        }

        public async Task<IActionResult> RoleManagement(string userId)
        {
            var user = await _applicationUserService.GetUserByIdAsync(userId);

            if (user == null) return NotFound();

            var userRoleList = new UserRoleList
            {
                ApplicationUser = user,
                RolesList = await _userManager.GetRolesAsync(user)
            };

            return View(userRoleList);
        }

        [HttpPost]
        [Authorize(Roles = $"{SD.RoleAdmin}")]
        public async Task<IActionResult> RoleManagement(UserRoleList userRoleList)
        {
            var user = await _applicationUserService.GetUserByIdAsync(userRoleList.ApplicationUser.Id);

            if (user == null) return View(userRoleList);

            var userRole = await _userManager.GetRolesAsync(user);

            await _userManager.RemoveFromRolesAsync(user, userRole);
            await _userManager.AddToRoleAsync(user, userRoleList.Role);

            TempData["success"] = $"User role changed from {string.Join(" ", userRole)} to {userRoleList.Role}";

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> PasswordReset(string userId)
        {
            var user = await _applicationUserService.GetUserByIdAsync(userId);

            if (user == null) return NotFound();

            var passwordReset = new PasswordResetVM
            {
                ApplicationUser = user
            };

            return View(passwordReset);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PasswordReset(PasswordResetVM passwordResetVM)
        {
            var user = await _applicationUserService.GetUserByIdAsync(passwordResetVM.ApplicationUser.Id);

            if (user == null) return NotFound();

            if (passwordResetVM.NewPassword != passwordResetVM.ConfirmPassword)
            {
                TempData["error"] = "Passwords does not matches";
                return RedirectToAction("PasswordReset", new { userId = passwordResetVM.ApplicationUser.Id });
            }

            var paswordResetToken = await _userManager.GeneratePasswordResetTokenAsync(user);
            var res = await _userManager.ResetPasswordAsync(user, paswordResetToken, passwordResetVM.NewPassword);

            return RedirectToAction("Index");
        }

        #region API_CALLS
        [AllowAnonymous]
        public async Task<IActionResult> GetAll()
        {
            var users = await _applicationUserService.GetAllUsersAsync();

            List<UserRoleList> userRoleList = new List<UserRoleList>();

            foreach (var user in users)
            {
                userRoleList.Add(
                    new UserRoleList
                    {
                        ApplicationUser = user,
                        RolesList = await _userManager.GetRolesAsync(user)
                    }
                );
            }

            return Json(new { data = userRoleList });
        }

        [HttpPost]
        public async Task<IActionResult> LockUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null) return NotFound();

            var enableLockoutResult = await _userManager.SetLockoutEnabledAsync(user, true);

            if (!enableLockoutResult.Succeeded) return StatusCode(StatusCodes.Status405MethodNotAllowed);

            var lockoutEndDate = DateTimeOffset.UtcNow.AddYears(1000);
            var setLockoutDateResult = await _userManager.SetLockoutEndDateAsync(user, lockoutEndDate);

            return Ok(setLockoutDateResult.Succeeded);
            //return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> UnlockUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);

            if (user == null) return NotFound();

            var lockoutEndDate = DateTime.UtcNow;
            var setLockoutDateResult = await _userManager.SetLockoutEndDateAsync(user, lockoutEndDate);

            return Ok(setLockoutDateResult.Succeeded);
        }
        #endregion

    }
}
