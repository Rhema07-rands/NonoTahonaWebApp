// Controllers/UsersController.cs
using Microsoft.AspNetCore.Mvc;
using NonoTahonaWebApp.Data;
using NonoTahonaWebApp.Models;
using System.Security.Claims; // Required for ClaimTypes
using Microsoft.AspNetCore.Authentication; // Required for HttpContext.SignInAsync/SignOutAsync
using Microsoft.EntityFrameworkCore; // Required for ToListAsync, FindAsync, AnyAsync
using System.Threading.Tasks; // Required for async/await
using Microsoft.AspNetCore.Authorization; // Required for [Authorize] and [AllowAnonymous]
using System.Collections.Generic; // Required for List<Claim>
using BCrypt.Net; // Required for BCrypt.Net.BCrypt (ensure BCrypt.Net-Next NuGet package is installed)

namespace NonoTahonaWebApp.Controllers
{
    public class UsersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public UsersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Users (Admin view of all users)
        [Authorize(Policy = "AdminRequired")] // Only admins can view all users
        public async Task<IActionResult> Index()
        {
            // This will pass a List<User> to the view, so the view can iterate and access properties like LastLogin
            return View(await _context.Users.ToListAsync());
        }

        // GET: Users/Details (User's own profile)
        [Authorize] // Any logged-in user can view their own details
        public async Task<IActionResult> Details()
        {
            // Get the user's ID from their claims (ClaimsPrincipal)
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                TempData["ErrorMessage"] = "User not found or not logged in.";
                return RedirectToAction("Login", "Users");
            }

            // Fetch the User object from the database using the ID
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                TempData["ErrorMessage"] = "User profile not found.";
                return NotFound();
            }

            return View(user); // Pass the User database model to the view
        }

        // GET: Users/Register
        [AllowAnonymous] // Allow unauthenticated users to register
        public IActionResult Register()
        {
            return View();
        }

        // POST: Users/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Register([Bind("Username,Email,PasswordHash")] User user)
        {
            // Remove properties from ModelState validation that are not directly bound from the form
            ModelState.Remove("Id");
            ModelState.Remove("CreatedAt");
            ModelState.Remove("Role"); // Role is set by default, not from form input
            ModelState.Remove("LastLogin");

            if (ModelState.IsValid)
            {
                // Check if username already exists in the database
                if (await _context.Users.AnyAsync(u => u.Username == user.Username))
                {
                    ModelState.AddModelError("Username", "Username already exists. Please choose a different one.");
                    return View(user);
                }

                // Check if email already exists in the database
                if (await _context.Users.AnyAsync(u => u.Email == user.Email))
                {
                    ModelState.AddModelError("Email", "Email already registered. Please use a different one or log in.");
                    return View(user);
                }

                // Hash the provided password using BCrypt.Net-Next
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.PasswordHash);
                user.Role = "User"; // Assign default role
                user.CreatedAt = DateTime.UtcNow; // Set creation timestamp
                user.LastLogin = null; // Set last login to null initially

                _context.Add(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Registration successful! Please log in.";
                return RedirectToAction(nameof(Login));
            }
            return View(user);
        }

        // GET: Users/Login
        [AllowAnonymous]
        public IActionResult Login()
        {
            return View();
        }

        // POST: Users/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            // Find the user in the database by username
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);

            // Verify user exists and the provided password matches the hashed password
            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash)) // Use PasswordHash for verification
            {
                TempData["ErrorMessage"] = "Invalid username or password.";
                return View();
            }

            // Create claims for the authenticated user
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), // User ID from DB
                new Claim(ClaimTypes.Name, user.Username), // Username from DB
                new Claim(ClaimTypes.Email, user.Email) // Email from DB
            };

            // Add role claim based on the user's role from the database
            if (!string.IsNullOrEmpty(user.Role)) // Ensure role is not null or empty
            {
                claims.Add(new Claim(ClaimTypes.Role, user.Role));
            }

            // Create a ClaimsIdentity with the specified authentication scheme
            var claimsIdentity = new ClaimsIdentity(claims, "CookieAuth");

            // Define authentication properties (e.g., persistence, expiration)
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
            };

            // Sign in the user using the "CookieAuth" scheme
            await HttpContext.SignInAsync("CookieAuth", new ClaimsPrincipal(claimsIdentity), authProperties);

            // Update LastLogin timestamp in the database
            user.LastLogin = DateTime.UtcNow;
            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Logged in successfully!";
            return RedirectToAction("Index", "Home"); // Redirect to home page after successful login
        }

        // POST: Users/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize] // Only logged-in users can log out
        public async Task<IActionResult> Logout()
        {
            // Sign out the user from the "CookieAuth" scheme
            await HttpContext.SignOutAsync("CookieAuth");
            TempData["SuccessMessage"] = "You have been logged out.";
            return RedirectToAction("Index", "Home");
        }

        // GET: Users/Edit (User's own profile)
        [Authorize]
        public async Task<IActionResult> Edit()
        {
            // Get the user's ID from their claims
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                TempData["ErrorMessage"] = "User not found or not logged in.";
                return RedirectToAction("Login", "Users");
            }

            // Fetch the User object from the database
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound();
            }
            return View(user); // Pass the User database model to the view
        }

        // POST: Users/Edit (User's own profile)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]
        public async Task<IActionResult> Edit([Bind("Id,Username,Email,PasswordHash")] User user) // Bind Email and PasswordHash
        {
            // Ensure the user trying to edit is the currently logged-in user
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int currentUserId) || currentUserId != user.Id)
            {
                TempData["ErrorMessage"] = "Unauthorized attempt to edit user profile.";
                return Forbid(); // Or handle as unauthorized access
            }

            // Remove properties from ModelState validation if they are not being updated or are managed internally
            if (string.IsNullOrEmpty(user.PasswordHash))
            {
                ModelState.Remove("PasswordHash"); // If password field is empty, don't validate/update it
            }
            ModelState.Remove("Role"); // Role is not editable by user
            ModelState.Remove("CreatedAt");
            ModelState.Remove("LastLogin");

            if (ModelState.IsValid)
            {
                try
                {
                    var userToUpdate = await _context.Users.FindAsync(user.Id);
                    if (userToUpdate == null)
                    {
                        return NotFound();
                    }

                    // Check for duplicate username if changed
                    if (userToUpdate.Username != user.Username && await _context.Users.AnyAsync(u => u.Username == user.Username))
                    {
                        ModelState.AddModelError("Username", "Username already exists. Please choose a different one.");
                        return View(user);
                    }

                    // Check for duplicate email if changed
                    if (userToUpdate.Email != user.Email && await _context.Users.AnyAsync(u => u.Email == user.Email))
                    {
                        ModelState.AddModelError("Email", "Email already registered. Please use a different one.");
                        return View(user);
                    }

                    userToUpdate.Username = user.Username;
                    userToUpdate.Email = user.Email; // Update email
                    if (!string.IsNullOrEmpty(user.PasswordHash))
                    {
                        userToUpdate.PasswordHash = BCrypt.Net.BCrypt.HashPassword(user.PasswordHash); // Hash and update new password
                    }

                    _context.Update(userToUpdate);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!UserExists(user.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                TempData["SuccessMessage"] = "Profile updated successfully!";
                return RedirectToAction(nameof(Details));
            }
            return View(user);
        }

        // GET: Users/ChangeRole/5 (Admin Only)
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> ChangeRole(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.FindAsync(id);
            if (user == null)
            {
                return NotFound();
            }
            return View(user); // Pass the User database model to the view
        }

        // POST: Users/ChangeRole/5 (Admin Only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> ChangeRole(int id, [Bind("Id,Role")] User user)
        {
            if (id != user.Id)
            {
                return NotFound();
            }

            // Clear ModelState to re-validate only the bound properties (Id, Role)
            ModelState.Clear();
            // Manually validate Id and Role from the bound model
            // FIX: Fully qualify the User type to avoid ambiguity with ClaimsPrincipal
            if (TryValidateModel(user, nameof(NonoTahonaWebApp.Models.User.Id)) &&
                TryValidateModel(user, nameof(NonoTahonaWebApp.Models.User.Role)))
            {
                var userToUpdate = await _context.Users.FindAsync(user.Id);
                if (userToUpdate == null)
                {
                    return NotFound();
                }

                userToUpdate.Role = user.Role; // Update the role
                _context.Update(userToUpdate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Role for {userToUpdate.Username} updated to {userToUpdate.Role}.";
                return RedirectToAction(nameof(Index)); // Redirect back to user list
            }
            return View(user);
        }

        // GET: Users/Delete/5 (Admin Only)
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users.FirstOrDefaultAsync(m => m.Id == id);
            if (user == null)
            {
                return NotFound();
            }

            return View(user); // Pass the User database model to the view
        }

        // POST: Users/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "AdminRequired")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User '{user.Username}' deleted successfully!";
            }
            return RedirectToAction(nameof(Index));
        }

        private bool UserExists(int id)
        {
            return _context.Users.Any(e => e.Id == id);
        }
    }
}
