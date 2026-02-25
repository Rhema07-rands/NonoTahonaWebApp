// Controllers/AdminController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using NonoTahonaWebApp.Data; // NEW
using NonoTahonaWebApp.Models; // NEW
using System.Threading.Tasks; // NEW
using Microsoft.EntityFrameworkCore; // NEW

namespace NonoTahonaWebApp.Controllers
{
    [Authorize(Policy = "AdminRequired")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context; // NEW: Inject DbContext

        public AdminController(ApplicationDbContext context) // NEW: Constructor
        {
            _context = context;
        }

        // GET: /Admin
        public IActionResult Index()
        {
            return View();
        }

        // GET: /Admin/ManageUsers
        public IActionResult ManageUsers()
        {
            return RedirectToAction("Index", "Users");
        }

        // GET: /Admin/ManageProducts
        public IActionResult ManageProducts()
        {
            return RedirectToAction("Index", "Products");
        }

        // --- NEW: Manage Application Settings ---
        // GET: /Admin/ManageSettings
        public async Task<IActionResult> ManageSettings()
        {
            // Fetch the shipping fee setting
            var shippingFeeSetting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == "ShippingFee");

            // If not found (should be seeded by Program.cs, but fallback), create a default
            if (shippingFeeSetting == null)
            {
                shippingFeeSetting = new AppSetting { Key = "ShippingFee", Value = "5000", Description = "Standard shipping fee in Naira" };
                _context.AppSettings.Add(shippingFeeSetting);
                await _context.SaveChangesAsync();
            }

            return View(shippingFeeSetting);
        }

        // POST: /Admin/ManageSettings
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ManageSettings([Bind("Key,Value,Description")] AppSetting setting)
        {
            if (setting.Key != "ShippingFee")
            {
                TempData["ErrorMessage"] = "Only 'ShippingFee' setting is editable via this form.";
                return RedirectToAction(nameof(ManageSettings));
            }

            // Basic validation for numeric value
            if (!decimal.TryParse(setting.Value, out _))
            {
                ModelState.AddModelError("Value", "Shipping fee must be a valid number.");
                return View(setting); // Return to view with error
            }

            var existingSetting = await _context.AppSettings.FirstOrDefaultAsync(s => s.Key == setting.Key);

            if (existingSetting != null)
            {
                existingSetting.Value = setting.Value;
                existingSetting.Description = setting.Description; // Update description too
                _context.Update(existingSetting);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Shipping fee updated successfully!";
            }
            else
            {
                // This case should ideally not happen if seeded, but for safety
                _context.AppSettings.Add(setting);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Shipping fee added successfully!";
            }

            return RedirectToAction(nameof(ManageSettings));
        }
    }
}
