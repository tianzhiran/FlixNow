using Microsoft.AspNetCore.Mvc;
using FlixNow.Models;
using System.Linq;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
namespace FlixNow.Controllers

{
    // Controller for handling user account actions (registration and login)
    public class AccountController : Controller
    {
        // Database context for accessing Users table
        private readonly AppDbContext _context;

        // Constructor: DI will automatically inject AppDbContext
        public AccountController(AppDbContext context)
        {
            _context = context;
        }
        [Authorize(Roles = "Admin")]
        public IActionResult AdminDashboard()
        {
            return View();
        }
        // Show the registration page   
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        // Handle registration form submission
        [HttpPost]
        public IActionResult Register(User user)
        {
            // Check if the email already registered
            var exists = _context.Users.Any(u => u.Email == user.Email);
            if (exists)
            {
                ModelState.AddModelError("Email", "This email has already been registered.");
                return View(user);
            }

            user.Role = "Customer"; // the Role will be set by Customer, can be changed in database
            if (ModelState.IsValid)
            {
                _context.Users.Add(user);
                _context.SaveChanges();
                return RedirectToAction("Login");
            }
            return View(user);
        }

        // Show the login page
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Handle login form submission
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, string returnUrl)
        {
            // Find the user using by chenking the email and password
            var user = _context.Users.FirstOrDefault(u => u.Email == email && u.Password == password);
            if (user != null)
            {
                var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, user.Email),
            new Claim(ClaimTypes.Role, user.Role)
        };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true
                };

                await HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(claimsIdentity),
                    authProperties);

               
              
                    // jump to the movies index page
                    return RedirectToAction("Index", "Movies");
                
            }
            ViewBag.Error = "Invalid email or password";
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            HttpContext.Session.Clear(); // 可选：清空 Session
            return RedirectToAction("Login", "Account"); // after logout, the page will jump to the login page
        }
        [Authorize]
        public IActionResult Profile()
        {
            // The profile will show your email 
            string email = User.Identity.Name;
            var user = _context.Users.FirstOrDefault(u => u.Email == email);

            if (user == null)
                return NotFound();

            return View(user);
        }

        
    }
}
