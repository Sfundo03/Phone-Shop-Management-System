using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using OnlineStore.Models;
using OnlineStore.Services;

namespace OnlineStore.Controllers
{
    [Authorize]
    public class CartController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IProductService _productService;

        public CartController()
        {
            _context = new ApplicationDbContext();
            _productService = new ProductService(_context);
        }

        // GET: Cart/Index
        public async Task<ActionResult> Index()
        {
            var userId = User.Identity.GetUserId();
            var cart = await _context.Carts
                .Include(c => c.CartItems.Select(ci => ci.Product))
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            return View(cart);
        }

        // POST: Cart/AddToCart
        [HttpPost]
        public async Task<ActionResult> AddToCart(int productId, string color, int quantity = 1)
        {
            var userId = User.Identity.GetUserId();
            var product = await _context.Products.FindAsync(productId);

            if (product == null || !product.InStock || product.Quantity < quantity)
            {
                TempData["Error"] = "Product not available in requested quantity";
                return RedirectToAction("Index", "Products");
            }

            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
            }

            var existingItem = cart.CartItems.FirstOrDefault(ci => ci.ProductId == productId && ci.SelectedColor == color);

            if (existingItem != null)
            {
                existingItem.Quantity += quantity;
                existingItem.Price = product.Price;
            }
            else
            {
                cart.CartItems.Add(new CartItem
                {
                    ProductId = productId,
                    Quantity = quantity,
                    SelectedColor = color,
                    Price = product.Price
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = "Product added to cart!";
            return RedirectToAction("Index", "Products");
        }

        // POST: Cart/UpdateCartItem
        [HttpPost]
        public async Task<ActionResult> UpdateCartItem(int cartItemId, int quantity)
        {
            var cartItem = await _context.CartItems.FindAsync(cartItemId);
            if (cartItem != null && quantity > 0)
            {
                cartItem.Quantity = quantity;
                await _context.SaveChangesAsync();
            }
            else if (cartItem != null && quantity <= 0)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
        }

        // GET: Cart/GetCartCount
        public async Task<JsonResult> GetCartCount()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return Json(0, JsonRequestBehavior.AllowGet);
            }

            var userId = User.Identity.GetUserId();
            var cart = await _context.Carts
                .Include(c => c.CartItems)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            int count = cart?.CartItems?.Sum(c => c.Quantity) ?? 0;
            return Json(count, JsonRequestBehavior.AllowGet);
        }

        // POST: Cart/RemoveFromCart
        [HttpPost]
        public async Task<ActionResult> RemoveFromCart(int cartItemId)
        {
            var cartItem = await _context.CartItems.FindAsync(cartItemId);
            if (cartItem != null)
            {
                _context.CartItems.Remove(cartItem);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction("Index");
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