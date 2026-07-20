using BulkyBook.DataAccess.Data;
using BulkyBook.Models.ViewModels;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BulkyBookWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _applicationDbContext;
        public DashboardController(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<IActionResult>Index()
        {

            var orders = await _applicationDbContext.OrderHeaders.ToListAsync();
            var productsCount = await _applicationDbContext.Products.CountAsync();
            var userCounts = await _applicationDbContext.ApplicationUsers.CountAsync();

            DashboardViewModel dashboardViewModel = new()
            {
                TotalOrders = orders.Count,
                TotalProducts = productsCount,
                TotalUsers = userCounts,
                TotalRevenue = orders
                                .Where(o => o.OrderStatus == SD.StatusApproved || o.OrderStatus == SD.StatusShipped)
                                .Sum(o => o.OrderTotal)
            };

            return View(dashboardViewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetChartData()
        {
            var orders = await _applicationDbContext.OrderHeaders.ToListAsync();
            var products = await _applicationDbContext.Products.ToListAsync();
            var categories = await _applicationDbContext.Categories.ToListAsync();

            var now = DateTime.UtcNow;
            var sixMonthsAgo = now.AddMonths(-5);

            var monthlyRevenue = Enumerable.Range(0, 6).Select(i =>
            {
                var month = sixMonthsAgo.AddMonths(i);
                var revenue = orders.Where(o => o.OrderDate.Year == month.Year && o.OrderDate.Month == month.Month
                && (o.OrderStatus == SD.StatusApproved || o.OrderStatus == SD.StatusShipped)).Sum(o => o.OrderTotal);

                return new { Label = month.ToString("MMM yyyy"), Revenue = revenue };
            }).ToList();

            // Orders by month (last 6 months)
            var monthlyOrders = Enumerable.Range(0, 6).Select(i =>
            {
                var month = sixMonthsAgo.AddMonths(i);
                var count = orders.Count(o => o.OrderDate.Year == month.Year && o.OrderDate.Month == month.Month);
                return new { Label = month.ToString("MMM yyyy"), Count = count };
            }).ToList();

            // Order status breakdown
            var statusBreakdown = orders
                .GroupBy(o => o.OrderStatus ?? "Unknown")
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToList();

            // Products per category
            var productsPerCategory = categories.Select(c => new
            {
                Category = c.Name,
                Count = products.Count(p => p.CategoryId == c.Id)
            }).ToList();

            return Json(new
            {
                monthlyRevenue,
                monthlyOrders,
                statusBreakdown,
                productsPerCategory
            });

        }
    }
}
