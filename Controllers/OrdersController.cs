using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using OnlineStore.Models;

namespace OnlineStore.Controllers
{
    [Authorize]
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public OrdersController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: Orders/Checkout
        public async Task<ActionResult> Checkout()
        {
            var userId = User.Identity.GetUserId();
            var cart = await _context.Carts
                .Include(c => c.CartItems.Select(ci => ci.Product))
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            var addresses = await _context.Addresses
                .Where(a => a.UserId == userId)
                .ToListAsync();

            ViewBag.Addresses = addresses;
            return View(cart);
        }

        // POST: Orders/CreateOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateOrder(DeliveryMethod deliveryMethod, int? addressId, string paymentMethod)
        {
            var userId = User.Identity.GetUserId();
            var cart = await _context.Carts
                .Include(c => c.CartItems.Select(ci => ci.Product))
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                return RedirectToAction("Index", "Cart");
            }

            // Check stock availability
            foreach (var item in cart.CartItems)
            {
                if (item.Product.Quantity < item.Quantity)
                {
                    TempData["Error"] = $"{item.Product.FullModelName} is out of stock";
                    return RedirectToAction("Index", "Cart");
                }
            }

            // Calculate totals
            decimal subtotal = cart.CartItems.Sum(ci => ci.Price * ci.Quantity);
            decimal deliveryFee = deliveryMethod == DeliveryMethod.Delivery ? 100 : 0;
            decimal total = subtotal + deliveryFee;

            // Create order
            var order = new Order
            {
                UserId = userId,
                DeliveryMethod = deliveryMethod,
                TotalAmount = total,
                DeliveryFee = deliveryFee,
                Status = OrderStatus.Pending,
                OrderDate = System.DateTime.Now,
                PaymentReference = $"ORD-{System.DateTime.Now.Ticks}",
                PaymentMethod = paymentMethod
            };

            if (deliveryMethod == DeliveryMethod.Delivery && addressId.HasValue)
            {
                order.AddressId = addressId;
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Create order items and update stock
            foreach (var item in cart.CartItems)
            {
                order.OrderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    Price = item.Price,
                    SelectedColor = item.SelectedColor
                });

                item.Product.Quantity -= item.Quantity;
                if (item.Product.Quantity == 0)
                {
                    item.Product.InStock = false;
                }
            }

            // Clear cart
            _context.CartItems.RemoveRange(cart.CartItems);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Order placed successfully! Order ID: " + order.Id;
            return RedirectToAction("MyOrders");
        }

        // GET: Orders/MyOrders
        public async Task<ActionResult> MyOrders()
        {
            var userId = User.Identity.GetUserId();
            var orders = await _context.Orders
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.DeliveryAddress)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: Orders/OrderDetails/{id}
        public async Task<ActionResult> OrderDetails(int id)
        {
            var userId = User.Identity.GetUserId();
            var order = await _context.Orders
                .Include(o => o.OrderItems.Select(oi => oi.Product))
                .Include(o => o.DeliveryAddress)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
            {
                return HttpNotFound();
            }

            return View(order);
        }

        // POST: Orders/CancelOrder
        [HttpPost]
        public async Task<ActionResult> CancelOrder(int id)
        {
            var userId = User.Identity.GetUserId();
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order != null && order.Status == OrderStatus.Pending)
            {
                order.Status = OrderStatus.Cancelled;

                // Restore stock
                foreach (var item in order.OrderItems)
                {
                    var product = await _context.Products.FindAsync(item.ProductId);
                    if (product != null)
                    {
                        product.Quantity += item.Quantity;
                        if (product.Quantity > 0)
                        {
                            product.InStock = true;
                        }
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "Order cancelled successfully";
            }

            return RedirectToAction("MyOrders");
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