using System;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using Microsoft.AspNet.Identity.EntityFramework;
using OnlineStore.Models;
using OnlineStore.Services;

namespace OnlineStore.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly IProductService _productService;
        private readonly ApplicationDbContext _context;

        public AdminController()
        {
            _context = new ApplicationDbContext();
            _productService = new ProductService(_context);
        }

        // Seed admin user if not exists
        public static void SeedAdminUser(UserManager<ApplicationUser> userManager)
        {
            var adminEmail = "admin@vusi.com";
            var adminPassword = "Vusi123@";

            var adminUser = userManager.FindByEmail(adminEmail);
            if (adminUser == null)
            {
                adminUser = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FullName = "System Administrator",
                    DateOfBirth = DateTime.Now.AddYears(-30),
                    SecurityQuestion1 = "What is your favorite color?",
                    SecurityAnswer1 = "Blue",
                    SecurityQuestion2 = "What city were you born in?",
                    SecurityAnswer2 = "Johannesburg"
                };

                var result = userManager.Create(adminUser, adminPassword);
                if (result.Succeeded)
                {
                    userManager.AddToRole(adminUser.Id, "Admin");
                }
            }
            else
            {
                if (!userManager.IsInRole(adminUser.Id, "Admin"))
                {
                    userManager.AddToRole(adminUser.Id, "Admin");
                }
            }
        }

        // GET: Admin/Dashboard
        public async Task<ActionResult> Dashboard()
        {
            var products = await _context.Products.ToListAsync();
            var orders = await _context.Orders.Include(o => o.OrderItems).ToListAsync();
            ViewBag.TotalProducts = products.Count(p => p.InStock);
            ViewBag.PendingOrders = orders.Count(o => o.Status == OrderStatus.Pending);
            ViewBag.TotalRevenue = orders.Where(o => o.Status == OrderStatus.Delivered).Sum(o => o.TotalAmount);
            ViewBag.TotalCustomers = await _context.Users.CountAsync();
            return View();
        }

        // GET: Admin/Products
        public async Task<ActionResult> Products()
        {
            var products = await _context.Products.ToListAsync();
            return View(products);
        }

        // GET: Admin/AddProduct
        public ActionResult AddProduct()
        {
            return View(new Product());
        }

        // POST: Admin/AddProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AddProduct(Product product)
        {
            if (ModelState.IsValid)
            {
                product.InStock = product.Quantity > 0;
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Product added successfully!";
                return RedirectToAction("Products");
            }
            return View(product);
        }

        // GET: Admin/EditProduct/{id}
        public async Task<ActionResult> EditProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View(product);
        }

        // POST: Admin/EditProduct
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> EditProduct(Product product)
        {
            if (ModelState.IsValid)
            {
                product.InStock = product.Quantity > 0;
                _context.Entry(product).State = EntityState.Modified;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Product updated successfully!";
                return RedirectToAction("Products");
            }
            return View(product);
        }

        // POST: Admin/DeleteProduct/{id}
        [HttpPost]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                product.InStock = false;
                product.Quantity = 0;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Product removed successfully!";
            }
            return RedirectToAction("Products");
        }

        // GET: Admin/Orders
        public async Task<ActionResult> Orders()
        {
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.DeliveryAddress)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return View(orders);
        }

        // POST: Admin/UpdateOrderStatus
        [HttpPost]
        public async Task<ActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order != null)
            {
                order.Status = status;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Order #{orderId} status updated to {status}";
            }
            return RedirectToAction("Orders");
        }

        // GET: Admin/OrderDetails/{id}
        public async Task<ActionResult> OrderDetails(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.DeliveryAddress)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _context.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}