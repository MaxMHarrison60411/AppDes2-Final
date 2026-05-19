using LibraryMS.Data;
using LibraryMS.Models;
using LibraryMS.Services;
using LibraryMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Controllers
{
    // ═══════════════════════════════════════════════════════════════
    //  HOME CONTROLLER
    // ═══════════════════════════════════════════════════════════════

    [Authorize]
    public class HomeController : Controller
    {
        private readonly IBookService _bookService;

        public HomeController(IBookService bookService)
            => _bookService = bookService;

        public async Task<IActionResult> Index()
        {
            // Show recent books on public landing page
            var result = await _bookService.GetBooksAsync(null, null, false, 1, 6);
            return View(result.Items);
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  ADMIN CONTROLLER  (SuperAdmin + Admin panel)
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Admin panel — restricted to SuperAdmin and Admin roles.
    /// Contains dashboard statistics and user management.
    /// SuperAdmin can manage Admin accounts; Admin cannot.
    /// </summary>
    [Authorize(Roles = "SuperAdmin,Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext          _db;
        private readonly UserManager<ApplicationUser>  _userManager;
        private readonly RoleManager<IdentityRole>     _roleManager;

        public AdminController(
            ApplicationDbContext         db,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole>    roleManager)
        {
            _db          = db;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // ── Dashboard ──────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Dashboard()
        {
            var vm = new DashboardViewModel
            {
                TotalBooks   = await _db.Books.CountAsync(b => b.IsActive),
                TotalMembers = await _db.Members.CountAsync(m => m.IsActive),
                ActiveLoans  = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Active),
                OverdueLoans = await _db.Loans.CountAsync(l => l.Status == LoanStatus.Overdue),
                TotalUsers   = await _db.Users.CountAsync()
            };

            return View(vm);
        }

        // ── User Management (list) ─────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> UserList()
        {
            var users = await _userManager.Users.ToListAsync();
            var userRoles = new Dictionary<string, IList<string>>();

            foreach (var u in users)
                userRoles[u.Id] = await _userManager.GetRolesAsync(u);

            ViewBag.UserRoles = userRoles;
            return View(users);
        }

        // ── Toggle user active/inactive (SuperAdmin only) ──────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> ToggleUser(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            // Prevent disabling your own account
            if (user.UserName == User.Identity!.Name)
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(UserList));
            }

            user.IsActive = !user.IsActive;
            await _userManager.UpdateAsync(user);

            TempData["Success"] = $"User '{user.FullName}' has been {(user.IsActive ? "activated" : "deactivated")}.";
            return RedirectToAction(nameof(UserList));
        }

        // ── Change user role (SuperAdmin only) ─────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> ChangeRole(string userId, string newRole)
        {
            var allowedRoles = new[] { SeedData.RoleSuperAdmin, SeedData.RoleAdmin, SeedData.RoleUser };
            if (!allowedRoles.Contains(newRole))
            {
                TempData["Error"] = "Invalid role.";
                return RedirectToAction(nameof(UserList));
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) return NotFound();

            var currentRoles = await _userManager.GetRolesAsync(user);
            await _userManager.RemoveFromRolesAsync(user, currentRoles);
            await _userManager.AddToRoleAsync(user, newRole);

            TempData["Success"] = $"Role updated to '{newRole}' for {user.FullName}.";
            return RedirectToAction(nameof(UserList));
        }
    }
}
