using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using OnlineStore.Models;
using OnlineStore.Services;

namespace OnlineStore.Controllers
{
    [Authorize]
    public class ProductsController : Controller
    {
        private readonly IProductService _productService;
        private readonly ApplicationDbContext _context;

        public ProductsController()
        {
            _context = new ApplicationDbContext();
            _productService = new ProductService(_context);
        }

        // GET: Products/Index
        public async Task<ActionResult> Index(string model, decimal? minPrice, decimal? maxPrice)
        {
            var products = await _productService.GetProductsByFilterAsync(model, minPrice, maxPrice);
            var models = await _productService.GetAvailableModelsAsync();

            ViewBag.Models = new SelectList(models);
            ViewBag.SelectedModel = model;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            return View(products);
        }

        // GET: Products/Details/{id}
        public async Task<ActionResult> Details(int id)
        {
            var product = await _productService.GetProductByIdAsync(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return View(product);
        }

        // GET: Products/GetModels
        public async Task<JsonResult> GetModels()
        {
            var models = await _productService.GetAvailableModelsAsync();
            return Json(models, JsonRequestBehavior.AllowGet);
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