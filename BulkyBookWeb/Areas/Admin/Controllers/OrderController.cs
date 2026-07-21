using BulkyBook.Business.Services.IServices;
using BulkyBook.Models;
using BulkyBook.Models.ViewModels;
using BulkyBook.Utility;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace BulkyBookWeb.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = SD.RoleAdmin)]
    public class OrderController : Controller
    {
        private readonly IOrderService _orderService;

        [BindProperty]
        public OrderHeader OrderHeader { get; set; }


        public OrderController(IOrderService productService)
        {
            _orderService = productService;
        }

        #region GET
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            //var products = await _orderService.GetAllProductsAsync();
            //return View(products);
            return View();
        }

        [AllowAnonymous]
        public async Task<IActionResult> Details(int orderId)
        {
            OrderHeader = await _orderService.GetOrderByIdAsync(orderId, includeUser: true, includeDetails: true);
            return View(OrderHeader);
        }
        #endregion

        [HttpPost]
        [Authorize(Roles = $"{SD.RoleAdmin}, {SD.RoleEmployee}")]
        [ActionName("Details")]
        public async Task<IActionResult> UpdateOrderDetails()
        {
            var orderHeader = await _orderService.GetOrderByIdAsync(OrderHeader.Id);

            orderHeader.Name = OrderHeader.Name;
            orderHeader.PhoneNumber = OrderHeader.PhoneNumber;
            orderHeader.StreetAddress = OrderHeader.StreetAddress;
            orderHeader.City = OrderHeader.City;
            orderHeader.State = OrderHeader.State;
            orderHeader.PostalCode = OrderHeader.PostalCode;


            if (!string.IsNullOrEmpty(orderHeader.Career) && orderHeader.OrderStatus == SD.StatusShipped)
                orderHeader.Career = OrderHeader.Career;

            if (!string.IsNullOrEmpty(orderHeader.TrackingNumber) && orderHeader.OrderStatus == SD.StatusShipped)
                orderHeader.TrackingNumber = OrderHeader.TrackingNumber;

            await _orderService.UpdateOrderAsync(orderHeader);

            TempData["success"] = "Order details updated successfully";

            return RedirectToAction("Details", new { orderId = orderHeader.Id });

        }

        [HttpPost]
        [Authorize(Roles = $"{SD.RoleAdmin}, {SD.RoleEmployee}")]
        public async Task<IActionResult> UpdateOrderStatus(string status)
        {
            var orderHeader = await _orderService.GetOrderByIdAsync(OrderHeader.Id);

            if (orderHeader == null)
            {
                TempData["error"] = "Order not found";
                return RedirectToAction("Index");
            }

            string successMessage;

            switch (status)
            {
                case SD.StatusInProcess:
                    await _orderService.UpdateOrderStatusAsync(OrderHeader.Id, status);
                    successMessage = "Order processing started";
                    break;
                case SD.StatusCancelled:
                    //await _orderService.UpdateOrderStatusAsync(OrderHeader.Id, status);
                    //successMessage = "Order refunded";
                    //break;
                case SD.StatusRefunded:
                    try
                    {
                        bool res = await _orderService.CancelOrderWithRefundAsync(OrderHeader.Id);

                        if (res)
                        {
                            successMessage = "Order Cancelled (Payment was processed)";
                        }
                        else
                        {
                            successMessage = "order cancelled successfully (No payment was processed)";
                        }
                    }
                    catch (Exception ex)
                    {
                        TempData["error"] = ex.Message;
                        return RedirectToAction(nameof(Details), new { orderId = orderHeader.Id });
                    }

                    break;
                case SD.StatusShipped:

                    if (string.IsNullOrEmpty(OrderHeader.Career) || string.IsNullOrEmpty(OrderHeader.TrackingNumber))
                    {
                        TempData["error"] = "Please provide both carrer and tracking number";
                        return RedirectToAction("Details", new { orderId = OrderHeader.Id });
                    }

                    await _orderService.UpdateOrderStatusAsync(OrderHeader.Id, status, OrderHeader.Career, OrderHeader.TrackingNumber);
                    successMessage = "Order shipped successfully";
                    break;
                default:
                    TempData["error"] = "Invalid status update request";
                    return RedirectToAction("Details", new { orderId = OrderHeader.Id });
            }

            TempData["success"] = successMessage;

            return RedirectToAction("Details", new { orderId = OrderHeader.Id });

        }


        #region API_Calls
        [AllowAnonymous]
        public async Task<IActionResult> GetAll(string status)
        {
            string? userId = null;

            if (!User.IsInRole(SD.RoleAdmin) && !User.IsInRole(SD.RoleEmployee))
            {
                var claimIdentity = (ClaimsIdentity)User.Identity;
                userId = claimIdentity?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (string.IsNullOrEmpty(userId)) return Unauthorized();
            }

            var orders = await _orderService.GetAllOrderAsync(userId, status, includeUser: true, includeDetails: true);
            return Json(new { data = orders });
        }

        #endregion


    }
}
