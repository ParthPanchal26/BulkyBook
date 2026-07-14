using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BulkyBookWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.RoleAdmin)]
    public class CategoryController : Controller
    {
        private readonly ICategoryService _categoryService;

        public CategoryController(ICategoryService categoryService)
        {
            _categoryService = categoryService;
        }

        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            var categories = await _categoryService.GetAllCategoriesAsync();
            return View("Index", categories);
        }

        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Create")]
        public async Task<IActionResult> CreatePOST(Category model)
        {

            if (!String.IsNullOrWhiteSpace(model.Name) && !await _categoryService.IsCategoryNameUniqueAsync(model.Name)) ModelState.AddModelError("", "Category already exist");

            if (!ModelState.IsValid) return View();

            await _categoryService.CreateCategoryAsync(model);

            TempData["success"] = "Category created successfully";

            return RedirectToAction("Index");
        }

        public async Task<IActionResult> Update(int? id)
        {
            if (id == null || id <= 0) return NotFound();

            var category = await _categoryService.GetCategoryByIdAsync(id.Value);

            if (category == null) return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Update")]
        public async Task<IActionResult> UpdatePOST(Category model)
        {

            if(!String.IsNullOrWhiteSpace(model.Name) && !await _categoryService.IsCategoryNameUniqueAsync(model.Name, model.Id)) ModelState.AddModelError("", "Category already exist");

            if (ModelState.IsValid)
            {
                await _categoryService.UpdateCategoryAsync(model);

                TempData["success"] = "Category updated successfully";

                return RedirectToAction("Index");
            }

            return View();

        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id <= 0) return NotFound();

            var category = await _categoryService.GetCategoryByIdAsync(id.Value);

            if (category == null) return NotFound();

            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeletePOST(int? id)
        {

            if(id == null || id <= 0) return BadRequest("Invalid category id");

            var category = await _categoryService.GetCategoryByIdAsync(id.Value);

            if (category == null) return NotFound();

            await _categoryService.DeleteCategoryAsync(id.Value);

            TempData["success"] = "Category deleted successfully";

            return RedirectToAction("Index");
        }

    }
}
