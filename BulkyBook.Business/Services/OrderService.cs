using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using BulkyBook.Utility;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;
using Stripe.Climate;
using Stripe.TestHelpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.Business.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _applicationDbContext;
        private readonly IConfiguration _configuration;

        public OrderService(ApplicationDbContext applicationDbContext, IConfiguration configuration)
        {
            _applicationDbContext = applicationDbContext;
            _configuration = configuration;
        }

        public async Task<bool> CancelOrderWithRefundAsync(int orderId)
        {
            var order = await _applicationDbContext.OrderHeaders.FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                throw new Exception($"Order with {orderId} not found");
            }

            if (order.OrderStatus == SD.StatusShipped)
            {
                throw new Exception($"Order can not be cancelled");
            }

            if (order.OrderStatus == SD.StatusCancelled || order.OrderStatus == SD.StatusRefunded)
            {
                throw new Exception($"Order can not be cancelled");
            }

            bool refundIssued = false;

            if (!string.IsNullOrEmpty(order.PaymentIntendID) &&
                (order.OrderStatus == SD.StatusApproved ||
                order.OrderStatus == SD.StatusInProcess))
            {
                try
                {
                    var options = new RefundCreateOptions { PaymentIntent = order.PaymentIntendID, Reason = RefundReasons.RequestedByCustomer };

                    var apikey = _configuration["Stripe:SecretKey"];

                    var client = new StripeClient(apikey);
                    var service = client.V1.Refunds;

                    //var service = new Stripe.RefundService();
                    Refund refund = service.Create(options);

                    if(refund.Status == "succeeded" || refund.Status == "pending")
                    {
                        refundIssued = true;
                        order.OrderStatus = SD.StatusRefunded;
                    }

                }
                catch (StripeException ex)
                {
                    order.OrderStatus = SD.StatusCancelled;
                    await _applicationDbContext.SaveChangesAsync();
                    throw new InvalidOperationException($"Stripe refund failed: {ex.Message}. Order has been cancelled, but refund must be processed manually.", ex);
                }
            }
            else
            {
                order.OrderStatus = SD.StatusCancelled;
            }
            await _applicationDbContext.SaveChangesAsync();
            return refundIssued;

        }

        public async Task<string> CreateStripeCheckoutSessionAsync(OrderHeader orderHeader, IEnumerable<ShoppingCart> cartItems, string domain)
        {

            if (orderHeader == null)
            {
                throw new ArgumentNullException(nameof(orderHeader));
            }

            if (cartItems == null || !cartItems.Any())
            {
                throw new ArgumentException("Cart items cannot be empty" + nameof(orderHeader));
            }

            var options = new SessionCreateOptions
            {
                SuccessUrl = $"{domain}/customer/cart/OrderConfirmation?id={orderHeader.Id}",
                CancelUrl = $"{domain}/customer/cart/index",
                LineItems = new List<SessionLineItemOptions>(),
                Mode = "payment",
                Metadata = new Dictionary<string, string>
                    {
                        {"orderID", orderHeader.Id.ToString() }
                    }
            };

            foreach (var item in cartItems)
            {
                var sessionLineItem = new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = (long)(item.Price * 100),
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Product.Title
                        }
                    },
                    Quantity = item.Count,
                };

                options.LineItems.Add(sessionLineItem);
            }

            var apikey = _configuration["Stripe:SecretKey"];

            var client = new StripeClient(apikey);
            var service = client.V1.Checkout.Sessions;
            Session session = service.Create(options);

            await UpdateStripePaymentAsync(orderHeader.Id, session.Id, session.PaymentIntentId);

            return session.Url;
        }

        public async Task<bool> VerifyStripePaymentAsync(OrderHeader orderHeader)
        {
            var apikey = _configuration["Stripe:SecretKey"];
            var client = new StripeClient(apikey);
            var service = client.V1.Checkout.Sessions;
            Session session = service.Get(orderHeader.SessionId);

            if (session.PaymentStatus.ToLower() == "paid")
            {
                await UpdateStripePaymentAsync(orderHeader.Id, session.Id, session.PaymentIntentId);
                await UpdateOrderStatusAsync(orderHeader.Id, SD.StatusApproved);
                return true;
            }
            else
            {
                return false;
            }
        }

        public async Task<OrderHeader> CreateOrderAsync(OrderHeader orderHeader)
        {
            _applicationDbContext.OrderHeaders.Add(orderHeader);
            await _applicationDbContext.SaveChangesAsync();
            return orderHeader;
        }

        public async Task<IEnumerable<OrderHeader>> GetAllOrderAsync(string? userId = null, string? status = null, bool includeUser = false, bool includeDetails = false)
        {
            var query = _applicationDbContext.OrderHeaders.AsQueryable();

            if (includeUser)
            {
                query = query.Include(u => u.ApplicationUser);
            }
            if (includeDetails)
            {
                query = query.Include(u => u.OrderDetails).ThenInclude(u => u.Product);
            }
            if (!string.IsNullOrEmpty(userId))
            {
                query = query.Where(u => u.ApplicationUserId == userId);
            }
            if (!string.IsNullOrEmpty(status) && status.ToLower() != "all")
            {
                if (status.ToLower() == "cancelled")
                {
                    query = query.Where(u => u.OrderStatus == SD.StatusCancelled || u.OrderStatus == SD.StatusRefunded);
                }
                else
                {
                    query = query.Where(u => u.OrderStatus.ToLower() == status.ToLower());
                }
            }
            return await query.ToListAsync();
        }

        public async Task<OrderHeader?> GetOrderByIdAsync(int id, bool includeUser = false, bool includeDetails = false)
        {
            var query = _applicationDbContext.OrderHeaders.AsQueryable();

            if (includeUser) query = query.Include(u => u.ApplicationUser);

            if (includeDetails) query = query.Include(d => d.OrderDetails).ThenInclude(p => p.Product);

            return await query.FirstOrDefaultAsync(o => o.Id == id);
        }

        public async Task UpdateOrderAsync(OrderHeader orderHeader)
        {
            _applicationDbContext.OrderHeaders.Update(orderHeader);
            await _applicationDbContext.SaveChangesAsync();
        }

        public async Task UpdateOrderStatusAsync(int id, string orderStatus, string? carrier = null, string? trackingNumber = null)
        {
            var order = await _applicationDbContext.OrderHeaders.FindAsync(id);

            if (order != null)
            {
                order.OrderStatus = orderStatus;

                if (orderStatus == SD.StatusShipped)
                {
                    order.ShippingDate = DateTime.UtcNow;

                    if (!string.IsNullOrEmpty(carrier))
                    {
                        order.Career = carrier;
                    }

                    if (!string.IsNullOrEmpty(trackingNumber))
                    {
                        order.TrackingNumber = trackingNumber;
                    }
                }

                await _applicationDbContext.SaveChangesAsync();

            }
            else
            {
                throw new Exception($"Order with {id} not found");
            }
        }

        public async Task UpdateStripePaymentAsync(int orderId, string sessionId, string paymentIntentId)
        {
            var order = await _applicationDbContext.OrderHeaders.FindAsync(orderId);

            if (order == null)
            {
                throw new Exception($"Order with {orderId} not found");
            }

            if (!string.IsNullOrEmpty(sessionId))
            {
                order.SessionId = sessionId;
            }

            if (!string.IsNullOrEmpty(paymentIntentId))
            {
                order.PaymentIntendID = paymentIntentId;
            }

            await _applicationDbContext.SaveChangesAsync();

        }

    }
}
