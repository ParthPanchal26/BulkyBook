using BulkyBook.Business.Services.IServices;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BulkyBookWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.RoleAdmin)]
    public class ProductController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductController(IProductService productService, ICategoryService categoryService, IWebHostEnvironment webHostEnvironment)
        {
            _productService = productService;
            _categoryService = categoryService;
            _webHostEnvironment = webHostEnvironment;
        }

        #region GET
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            //var products = await _productService.GetAllProductsAsync();
            //return View(products);
            return View();
        }

        #endregion

        #region Upsert

        public async Task<IActionResult> Upsert(int? id)
        {
            var categories = await _categoryService.GetAllCategoriesAsync();

            ProductViewModel productViewModel = new()
            {
                CategoryList = categories.Select(
                c => new SelectListItem
                {
                    Text = c.Name,
                    Value = c.Id.ToString()
                }),
                Product = new Product()
            };

            if (id == null || id <= 0)
            {
                return View(productViewModel);
            }
            else
            {
                productViewModel.Product = await _productService.GetProductByIdAsync(id.Value);
                return View(productViewModel);
            }

        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Upsert")]
        public async Task<ActionResult<Product>> UpsertPOST(ProductViewModel productVm, IFormFile? file)
        {
            if (!string.IsNullOrWhiteSpace(productVm.Product.Title) && !await _productService.IsProductTitleUnique(productVm.Product.Title, productVm?.Product?.Id))
            {
                ModelState.AddModelError("", "Product already exist");
            }

            if (file != null)
            {
                if (file.Length > 10485760)
                {
                    ModelState.AddModelError("", "File size more than 10MB, please upload a smaller size file.");
                }
            }

            if (!ModelState.IsValid)
            {
                var categories = await _categoryService.GetAllCategoriesAsync();

                productVm = new()
                {
                    CategoryList = categories.Select(
                    c => new SelectListItem
                    {
                        Text = c.Name,
                        Value = c.Id.ToString()
                    }),
                };

                return View(productVm);
            }

            string wwwRootPath = _webHostEnvironment.WebRootPath;

            if (file != null)
            {
                string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
                string productPath = Path.Combine("images", "products");
                string finalPath = Path.Combine(wwwRootPath, productPath);

                if (!Directory.Exists(finalPath))
                    Directory.CreateDirectory(finalPath);

                using (var fileStream = new FileStream(Path.Combine(finalPath, fileName), FileMode.Create))
                {
                    file.CopyTo(fileStream);
                }

                productVm.Product.ImageUrl = Path.Combine(@"\", productPath, fileName).Replace("\\", "/");
            }

            if(productVm.Product.Id == null || productVm.Product.Id == 0)
            {
                await _productService.CreateProductAsync(productVm.Product);
            }
            else 
            { 
                await _productService.UpdateProductAsync(productVm.Product);
            }


            TempData["success"] = "Product created successfully";

            return RedirectToAction("Index");
        }

        #endregion

        #region API_Calls
        [AllowAnonymous]
        public async Task<IActionResult> GetAllProducts()
        {
            var products = await _productService.GetAllProductsAsync();
            return Json(new { data = products });
        }

        [HttpDelete]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null || id <= 0)
            {
                TempData["error"] = "Invalid product ID";
                return Json(new { success = false, message = "Invalid Id" });
            }

            var productToDelete = await _productService.GetProductByIdAsync(id.Value);
            if (productToDelete == null)
            {
                return Json(new { success = false, message = "Product does not exist" });
            }

            if (!string.IsNullOrEmpty(productToDelete.ImageUrl))
            {
                var imagePath = Path.Combine(_webHostEnvironment.WebRootPath, productToDelete.ImageUrl.TrimStart('\\'));

                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            await _productService.DeleteProductAsync(id.Value);
            return Json(new { success = true, message = "Product Deleted Successfully" });
        }

        #endregion


    }
}
