using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using Microsoft.AspNet.Identity;
using OnlineStore.Models;
using Newtonsoft.Json;
using System.Net.Http;

namespace OnlineStore.Controllers
{
    [Authorize]
    public class AddressController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AddressController()
        {
            _context = new ApplicationDbContext();
        }

        // GET: Address/Index
        public async Task<ActionResult> Index()
        {
            var userId = User.Identity.GetUserId();
            var addresses = await _context.Addresses
                .Where(a => a.UserId == userId)
                .ToListAsync();
            return View(addresses);
        }

        // GET: Address/Add
        public ActionResult Add()
        {
            return View(new Address());
        }

        // POST: Address/Add
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Add(Address address)
        {
            if (ModelState.IsValid)
            {
                address.UserId = User.Identity.GetUserId();

                if (address.IsDefault)
                {
                    // Set all other addresses to non-default
                    var userAddresses = await _context.Addresses
                        .Where(a => a.UserId == address.UserId)
                        .ToListAsync();
                    foreach (var addr in userAddresses)
                    {
                        addr.IsDefault = false;
                    }
                }

                _context.Addresses.Add(address);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Address added successfully!";
                return RedirectToAction("Index");
            }
            return View(address);
        }

        // GET: Address/Edit/{id}
        public async Task<ActionResult> Edit(int id)
        {
            var userId = User.Identity.GetUserId();
            var address = await _context.Addresses
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (address == null)
            {
                return HttpNotFound();
            }
            return View(address);
        }

        // POST: Address/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(Address address)
        {
            if (ModelState.IsValid)
            {
                var userId = User.Identity.GetUserId();
                var existingAddress = await _context.Addresses
                    .FirstOrDefaultAsync(a => a.Id == address.Id && a.UserId == userId);

                if (existingAddress == null)
                {
                    return HttpNotFound();
                }

                if (address.IsDefault && !existingAddress.IsDefault)
                {
                    // Set all other addresses to non-default
                    var userAddresses = await _context.Addresses
                        .Where(a => a.UserId == userId && a.Id != address.Id)
                        .ToListAsync();
                    foreach (var addr in userAddresses)
                    {
                        addr.IsDefault = false;
                    }
                }

                existingAddress.StreetAddress = address.StreetAddress;
                existingAddress.City = address.City;
                existingAddress.Province = address.Province;
                existingAddress.PostalCode = address.PostalCode;
                existingAddress.IsDefault = address.IsDefault;
                existingAddress.Nickname = address.Nickname;
                existingAddress.ComplexName = address.ComplexName;
                existingAddress.DeliveryInstructions = address.DeliveryInstructions;

                await _context.SaveChangesAsync();
                TempData["Success"] = "Address updated successfully!";
                return RedirectToAction("Index");
            }
            return View(address);
        }

        // POST: Address/Delete/{id}
        [HttpPost]
        public async Task<ActionResult> Delete(int id)
        {
            var userId = User.Identity.GetUserId();
            var address = await _context.Addresses
                .FirstOrDefaultAsync(a => a.Id == id && a.UserId == userId);

            if (address != null)
            {
                _context.Addresses.Remove(address);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Address deleted successfully!";
            }

            return RedirectToAction("Index");
        }

        // Google Places API endpoint for address suggestions
        [HttpGet]
        public async Task<JsonResult> SuggestAddresses(string input)
        {
            if (string.IsNullOrEmpty(input) || input.Length < 3)
            {
                return Json(new { success = false, message = "Please enter at least 3 characters" }, JsonRequestBehavior.AllowGet);
            }

            // You need to get a Google Places API key from Google Cloud Console
            // Replace with your actual API key
            string apiKey = "YOUR_GOOGLE_PLACES_API_KEY";
            string url = $"https://maps.googleapis.com/maps/api/place/autocomplete/json?input={input}&types=address&components=country:za&key={apiKey}";

            using (var client = new HttpClient())
            {
                var response = await client.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<dynamic>(content);

                if (result.status == "OK")
                {
                    var suggestions = result.predictions;
                    return Json(new { success = true, suggestions }, JsonRequestBehavior.AllowGet);
                }
            }

            return Json(new { success = false, message = "Unable to fetch address suggestions" }, JsonRequestBehavior.AllowGet);
        }

        // Get address details from place ID
        [HttpGet]
        public async Task<JsonResult> GetAddressDetails(string placeId)
        {
            if (string.IsNullOrEmpty(placeId))
            {
                return Json(new { success = false }, JsonRequestBehavior.AllowGet);
            }

            string apiKey = "YOUR_GOOGLE_PLACES_API_KEY";
            string url = $"https://maps.googleapis.com/maps/api/place/details/json?placeid={placeId}&key={apiKey}";

            using (var client = new HttpClient())
            {
                var response = await client.GetAsync(url);
                var content = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<dynamic>(content);

                if (result.status == "OK")
                {
                    var details = result.result;
                    return Json(new { success = true, details }, JsonRequestBehavior.AllowGet);
                }
            }

            return Json(new { success = false }, JsonRequestBehavior.AllowGet);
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