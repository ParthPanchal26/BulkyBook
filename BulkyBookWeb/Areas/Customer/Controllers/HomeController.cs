using BulkyBook.Business.Services.IServices;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BulkyBookWeb.Areas.Customer.Controllers
{
    [Area("Customer")]
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;

        public HomeController(IProductService productService, ICategoryService categoryService)
        {
            _productService = productService;
            _categoryService = categoryService;
        }

        public async Task<IActionResult> Index()
        {
            var products = await _productService.GetAllProductsAsync();
            //var productsModel = products.Select(p =>
            //    new Product
            //    {
            //        Id = p.Id,
            //        Author = p.Author,
            //        Category = p.Category,
            //        CategoryId = p.CategoryId,
            //        Description = p.Description,
            //        ImageUrl = p.ImageUrl,
            //        ISBN = p.ISBN,
            //        ListPrice = p.ListPrice,
            //        Price = p.Price,
            //        Price100 = p.Price100,
            //        Price50 = p.Price50,
            //        Title = p.Title
            //    }
            //);

            return View(products);
        }

        public async Task<IActionResult> Details(int? id)
        {
            if (id == null || id <= 0) return View("Index");
            var product = await _productService.GetProductByIdAsync(id.Value);
            return View(product);
        }

        public IActionResult Privacy()
        {
            return View();
        }

    }
}
