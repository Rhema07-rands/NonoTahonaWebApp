using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NonoTahonaWebApp.Data;
using NonoTahonaWebApp.Models;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http; // For session management
using System.Collections.Generic; // For List<CartItem>
using System.Text.Json; // For serializing/deserializing session data
using System.Security.Claims; // For Claims, User.FindFirst
using Microsoft.AspNetCore.Authorization; // For [Authorize] attribute

namespace NonoTahonaWebApp.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // --- Customer View: Product Listing (Index) ---
        // GET: Products
        public async Task<IActionResult> Index()
        {
            var products = await _context.Products.ToListAsync();
            return View(products);
        }

        // --- Customer View: Product Details ---
        // GET: Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // --- Shopping Cart: Add to Cart ---
        // POST: Products/AddToCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize] // Requires login to add to cart
        public async Task<IActionResult> AddToCart(int productId, int quantity = 1)
        {
            // Ensure user is logged in
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                // This redirect is a fallback, [Authorize] attribute should handle most cases
                TempData["ErrorMessage"] = "You must be logged in to add items to your cart.";
                return RedirectToAction("Login", "Users");
            }

            if (quantity <= 0)
            {
                TempData["ErrorMessage"] = "Quantity must be at least 1.";
                return RedirectToAction(nameof(Details), new { id = productId });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                TempData["ErrorMessage"] = "Product not found.";
                return RedirectToAction(nameof(Index));
            }

            // Get or Create User's Cart
            var userCart = await _context.Carts
                                        .Include(c => c.CartItems) // Include existing cart items
                                        .FirstOrDefaultAsync(c => c.UserId == userId);

            if (userCart == null)
            {
                userCart = new Cart { UserId = userId };
                _context.Carts.Add(userCart);
                await _context.SaveChangesAsync(); // Save cart to get its Id
            }

            // Check if item already exists in cart
            var existingCartItem = userCart.CartItems.FirstOrDefault(ci => ci.ProductId == productId);

            if (existingCartItem != null)
            {
                existingCartItem.Quantity += quantity;
            }
            else
            {
                userCart.CartItems.Add(new CartItem
                {
                    ProductId = product.Id,
                    Quantity = quantity
                    // Product and Cart navigation properties will be set by EF Core
                });
            }

            await _context.SaveChangesAsync(); // Save changes to cart items

            TempData["SuccessMessage"] = $"{quantity} x {product.Name} added to cart!";
            return RedirectToAction(nameof(ViewCart));
        }


        // --- Shopping Cart: View Cart ---
        // GET: Products/ViewCart or /Cart
        [Authorize] // Users must be logged in to view their cart
        public async Task<IActionResult> ViewCart()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                // This should rarely happen with [Authorize] but good for safety
                TempData["ErrorMessage"] = "Please log in to view your cart.";
                return RedirectToAction("Login", "Users");
            }

            // Fetch the user's cart including its items and related product details
            // IMPORTANT: Use .ThenInclude(ci => ci.Product) to load product data
            var userCart = await _context.Carts
                                        .Include(c => c.CartItems)
                                            .ThenInclude(ci => ci.Product) // Eager load Product details for each CartItem
                                        .FirstOrDefaultAsync(c => c.UserId == userId);

            // Pass only the list of CartItems to the view. If no cart, pass empty list.
            // If userCart is null, or has no items, return an empty list.
            return View(userCart?.CartItems.ToList() ?? new List<CartItem>());
        }

        // --- Shopping Cart: Update Cart Item Quantity ---
        // POST: Products/UpdateCartItem
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> UpdateCartItem(int productId, int quantity)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                TempData["ErrorMessage"] = "Please log in to update your cart.";
                return RedirectToAction("Login", "Users");
            }

            var userCart = await _context.Carts
                                        .Include(c => c.CartItems)
                                        .FirstOrDefaultAsync(c => c.UserId == userId);

            if (userCart == null)
            {
                TempData["ErrorMessage"] = "Your cart was not found.";
                return RedirectToAction(nameof(ViewCart));
            }

            var existingItem = userCart.CartItems.FirstOrDefault(item => item.ProductId == productId);

            if (existingItem != null)
            {
                if (quantity <= 0)
                {
                    userCart.CartItems.Remove(existingItem); // Remove item if quantity is 0 or less
                    _context.CartItems.Remove(existingItem); // Also remove from DbContext tracking
                    // Fetch product name for success message, if product was loaded
                    TempData["SuccessMessage"] = $"{_context.Products.Find(productId)?.Name ?? "Item"} removed from cart.";
                }
                else
                {
                    existingItem.Quantity = quantity; // Update quantity
                    TempData["SuccessMessage"] = $"{_context.Products.Find(productId)?.Name ?? "Item"} quantity updated to {quantity}.";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "Item not found in your cart.";
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ViewCart));
        }

        // --- Shopping Cart: Remove from Cart ---
        // POST: Products/RemoveFromCart
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> RemoveFromCart(int productId)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                TempData["ErrorMessage"] = "Please log in to modify your cart.";
                return RedirectToAction("Login", "Users");
            }

            var userCart = await _context.Carts
                                        .Include(c => c.CartItems)
                                        .FirstOrDefaultAsync(c => c.UserId == userId);

            if (userCart == null)
            {
                TempData["ErrorMessage"] = "Your cart was not found.";
                return RedirectToAction(nameof(ViewCart));
            }

            var itemToRemove = userCart.CartItems.FirstOrDefault(item => item.ProductId == productId);

            if (itemToRemove != null)
            {
                // Fetch product name for success message before removing
                var productName = _context.Products.Find(productId)?.Name;

                userCart.CartItems.Remove(itemToRemove);
                _context.CartItems.Remove(itemToRemove); // Also remove from DbContext tracking
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{productName ?? "Item"} removed from cart.";
            }
            else
            {
                TempData["ErrorMessage"] = "Item not found in cart.";
            }

            return RedirectToAction(nameof(ViewCart));
        }

        // --- ADMIN SIDE: Product Management CRUD (These actions are kept for backend, but NOT linked from customer UI) ---
        // These will be protected by [Authorize(Policy = "AdminRequired")] in the AdminController or directly here if needed.

        // GET: Products/Create (Admin)
        [Authorize(Policy = "AdminRequired")] // Protect with admin policy
        public IActionResult Create()
        {
            return View();
        }

        // POST: Products/Create (Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> Create([Bind("Name,Description,Price,ImageUrl,Category")] Product product)
        {
            ModelState.Remove("Id");
            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                product.CreatedAt = DateTime.UtcNow;
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Product '{product.Name}' added successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        // GET: Products/Edit/5 (Admin)
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }

        // POST: Products/Edit/5 (Admin)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Price,ImageUrl,Category")] Product product)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            ModelState.Remove("CreatedAt");

            if (ModelState.IsValid)
            {
                try
                {
                    var productToUpdate = await _context.Products.FindAsync(id);
                    if (productToUpdate == null)
                    {
                        return NotFound();
                    }

                    productToUpdate.Name = product.Name;
                    productToUpdate.Description = product.Description;
                    productToUpdate.Price = product.Price;
                    productToUpdate.ImageUrl = product.ImageUrl;
                    productToUpdate.Category = product.Category;

                    _context.Update(productToUpdate);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData["SuccessMessage"] = $"Product '{product.Name}' updated successfully!";
                return RedirectToAction(nameof(Index));
            }
            return View(product);
        }

        // GET: Products/Delete/5 (Admin)
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products.FirstOrDefaultAsync(m => m.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // POST: Products/Delete/5 (Admin)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Product '{product.Name}' deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}
