using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentPerformanceManagment;
using StudentPerformanceManagment.Models;
using StudentPerformanceManagment.Models.ViewModel;

namespace IdentityDemo.Controllers
{
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly ApplicationDbContext _context;

        public AccountController(SignInManager<AppUser> signInManager,
                                 UserManager<AppUser> userManager,
                                 ApplicationDbContext context)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public IActionResult Login()
        {
            // Redirect authenticated users away from the login page
            if (User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Dashboard");
            }
            return View();
        }

        // LOGIN POST (Supports Email or PRN)
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Please enter your username/PRN and password";
                return View();
            }

            string identifier = email.Trim();
            string loginUserName = identifier;

            // Check if input is a 12-digit PRN or non-email identifier
            if (!identifier.Contains("@"))
            {
                var student = await _context.Students.Include(s => s.AppUser)
                    .FirstOrDefaultAsync(s => s.PRN == identifier);

                if (student != null && student.AppUser != null)
                {
                    loginUserName = student.AppUser.UserName ?? student.Email;
                }
            }
            else
            {
                var appUser = await _userManager.FindByEmailAsync(identifier);
                if (appUser != null && !string.IsNullOrEmpty(appUser.UserName))
                {
                    loginUserName = appUser.UserName;
                }
            }

            var result = await _signInManager.PasswordSignInAsync(
                loginUserName, password, false, false);

            if (result.Succeeded)
            {
                return RedirectToAction("Dashboard");
            }

            ViewBag.Error = "Invalid email, PRN, or password";
            return View();
        }

        // ROLE BASED DASHBOARD
        public async Task<IActionResult> Dashboard()
        {
            var user = await _userManager.GetUserAsync(User);
            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                TempData["UserController"] = "Admin";
                return RedirectToAction("Dashboard", "Admin"); 
            }

            if (await _userManager.IsInRoleAsync(user, "Staff"))
            {
                TempData["UserController"] = "Staff";

                return RedirectToAction("Dashboard", "Staff");
            }
            
                TempData["UserController"] = "Student";

            return RedirectToAction("Dashboard", "Student");


        }

        // LOGOUT
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction("Login");
        }
    }
}



