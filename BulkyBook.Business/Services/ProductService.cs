using BulkyBook.Business.Services.IServices;
using BulkyBook.DataAccess.Data;
using BulkyBook.Models;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace BulkyBook.Business.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _applicationDbContext;

        public ProductService(ApplicationDbContext applicationDbContext)
        {
            _applicationDbContext = applicationDbContext;
        }

        public async Task<IEnumerable<Product>> GetAllProductsAsync()
        {
            return await _applicationDbContext.Products.Include("Category").ToListAsync();
        }

        public async Task<Product?> GetProductByIdAsync(int id)
        {
            var product = await _applicationDbContext.Products.Include("Category").FirstOrDefaultAsync(p => p.Id == id) ?? throw new Exception("Product not found");
            return product;
        }

        public async Task<Product> CreateProductAsync(Product product)
        {
            await _applicationDbContext.Products.AddAsync(product);
            await _applicationDbContext.SaveChangesAsync();

            return product;
        }

        public async Task DeleteProductAsync(int id)
        {
            var product = await _applicationDbContext.Products.FindAsync(id) ?? throw new Exception("Product not found");

            _applicationDbContext.Products.Remove(product);
            await _applicationDbContext.SaveChangesAsync();
        }

        public async Task<bool> IsProductTitleUnique(string productTitle, int? productId)
        {
            if(productId.HasValue)
            {
                return !await _applicationDbContext.Products.AnyAsync(p => p.Title == productTitle && p.Id != productId);
            }
            else
            {
                return !await _applicationDbContext.Products.AnyAsync(p => p.Title == productTitle);
            }
        }

        public async Task UpdateProductAsync(Product product)
        {
            _applicationDbContext.Products.Update(product);
            await _applicationDbContext.SaveChangesAsync();
        }
    }
}
