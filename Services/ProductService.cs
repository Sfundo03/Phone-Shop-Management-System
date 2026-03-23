using OnlineStore.Models;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;

namespace OnlineStore.Services
{
    public interface IProductService
    {
        Task<List<Product>> GetAllProductsAsync();
        Task<List<Product>> GetProductsByFilterAsync(string model, decimal? minPrice, decimal? maxPrice);
        Task<Product> GetProductByIdAsync(int id);
        Task AddProductAsync(Product product);
        Task UpdateProductAsync(Product product);
        Task DeleteProductAsync(int id);
        Task<List<string>> GetAvailableModelsAsync();
    }

    public class ProductService : IProductService
    {
        private readonly ApplicationDbContext _context;

        public ProductService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<Product>> GetAllProductsAsync()
        {
            return await _context.Products.Where(p => p.InStock && p.Quantity > 0).ToListAsync();
        }

        public async Task<List<Product>> GetProductsByFilterAsync(string model, decimal? minPrice, decimal? maxPrice)
        {
            var query = _context.Products.Where(p => p.InStock && p.Quantity > 0).AsQueryable();

            if (!string.IsNullOrEmpty(model))
            {
                query = query.Where(p => p.Model == model);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(p => p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(p => p.Price <= maxPrice.Value);
            }

            return await query.ToListAsync();
        }

        public async Task<Product> GetProductByIdAsync(int id)
        {
            return await _context.Products.FindAsync(id);
        }

        public async Task AddProductAsync(Product product)
        {
            _context.Products.Add(product);
            await _context.SaveChangesAsync();
        }

        public async Task UpdateProductAsync(Product product)
        {
            _context.Entry(product).State = EntityState.Modified;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteProductAsync(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                product.InStock = false;
                product.Quantity = 0;
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<string>> GetAvailableModelsAsync()
        {
            return await _context.Products
                .Where(p => p.InStock)
                .Select(p => p.Model)
                .Distinct()
                .ToListAsync();
        }
    }
}