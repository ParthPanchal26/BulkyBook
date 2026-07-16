using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using BulkyBook.Utility;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.Business.Services
{
    public class OrderService : IOrderService
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public OrderService(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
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

                if(orderStatus == SD.StatusShipped) {
                    order.ShippingDate = DateTime.UtcNow;

                    if(!string.IsNullOrEmpty(carrier))
                    {
                        order.Career = carrier;
                    }

                    if(!string.IsNullOrEmpty(trackingNumber))
                    {
                        order.TrackingNumber = trackingNumber;
                    }
                }

                await _applicationDbContext.SaveChangesAsync();

            } else
            {
                throw new Exception($"Order with {id} not found");
            }
        }
    }
}
