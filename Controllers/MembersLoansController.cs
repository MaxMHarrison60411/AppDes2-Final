using LibraryMS.Models;
using LibraryMS.Services;
using LibraryMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace LibraryMS.Controllers
{
    // ═══════════════════════════════════════════════════════════════
    //  MEMBERS CONTROLLER
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Manages library patrons (Members). Admin/SuperAdmin can do full CRUD.
    /// Regular Users have read-only access.
    /// </summary>
    [Authorize]
    public class MembersController : Controller
    {
        private readonly IMemberService _memberService;
        private const int PageSize = 10;

        public MembersController(IMemberService memberService)
            => _memberService = memberService;

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? sortBy, bool sortDesc = false, int page = 1)
        {
            var result = await _memberService.GetMembersAsync(search, sortBy, sortDesc, page, PageSize);
            ViewBag.Search   = search;
            ViewBag.SortBy   = sortBy;
            ViewBag.SortDesc = sortDesc;
            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var member = await _memberService.GetByIdAsync(id);
            if (member == null) return NotFound();
            return View(member);
        }

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public IActionResult Create() => View(new MemberViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(MemberViewModel model)
        {
            // Server-side: check for duplicate email
            if (await _memberService.EmailExistsAsync(model.Email))
                ModelState.AddModelError("Email", "This email is already registered.");

            if (!ModelState.IsValid) return View(model);

            var member = new Member
            {
                FirstName = model.FirstName,
                LastName  = model.LastName,
                Email     = model.Email,
                Phone     = model.Phone,
                Address   = model.Address
            };

            await _memberService.CreateAsync(member);
            TempData["Success"] = $"Member '{member.FullName}' added. Membership #: {member.MembershipNumber}";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var member = await _memberService.GetByIdAsync(id);
            if (member == null) return NotFound();

            return View(new MemberViewModel
            {
                Id        = member.Id,
                FirstName = member.FirstName,
                LastName  = member.LastName,
                Email     = member.Email,
                Phone     = member.Phone,
                Address   = member.Address
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Edit(int id, MemberViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (await _memberService.EmailExistsAsync(model.Email, excludeId: id))
                ModelState.AddModelError("Email", "This email is already in use.");

            if (!ModelState.IsValid) return View(model);

            var member = await _memberService.GetByIdAsync(id);
            if (member == null) return NotFound();

            member.FirstName = model.FirstName;
            member.LastName  = model.LastName;
            member.Email     = model.Email;
            member.Phone     = model.Phone;
            member.Address   = model.Address;

            await _memberService.UpdateAsync(member);
            TempData["Success"] = $"Member '{member.FullName}' updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var member = await _memberService.GetByIdAsync(id);
            if (member == null) return NotFound();
            return View(member);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _memberService.SoftDeleteAsync(id);
            TempData["Success"] = "Member removed.";
            return RedirectToAction(nameof(Index));
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  LOANS CONTROLLER
    // ═══════════════════════════════════════════════════════════════

    /// <summary>
    /// Manages book loans: issuing, returning, and overdue tracking.
    /// </summary>
    [Authorize(Roles = "SuperAdmin,Admin")]
    public class LoansController : Controller
    {
        private readonly ILoanService   _loanService;
        private readonly IBookService   _bookService;
        private readonly IMemberService _memberService;
        private const int PageSize = 15;

        public LoansController(
            ILoanService loanService,
            IBookService bookService,
            IMemberService memberService)
        {
            _loanService   = loanService;
            _bookService   = bookService;
            _memberService = memberService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? filter, int page = 1)
        {
            // Update overdue statuses on every page load (simple approach)
            await _loanService.MarkOverdueAsync();

            var result = await _loanService.GetLoansAsync(search, filter, page, PageSize);
            ViewBag.Search = search;
            ViewBag.Filter = filter;

            // Status filter options for the dropdown
            ViewBag.StatusOptions = Enum.GetNames(typeof(LoanStatus))
                .Select(s => new SelectListItem(s, s, s == filter));

            return View(result);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var loan = await _loanService.GetByIdAsync(id);
            if (loan == null) return NotFound();
            return View(loan);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateLoanDropdowns(new LoanViewModel());
            return View(new LoanViewModel { DueDate = DateTime.Now.AddDays(14) });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LoanViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await PopulateLoanDropdowns(model);
                return View(model);
            }

            var (success, error) = await _loanService.CreateAsync(
                model.BookId, model.MemberId, model.DueDate, model.Notes);

            if (!success)
            {
                ModelState.AddModelError(string.Empty, error);
                await PopulateLoanDropdowns(model);
                return View(model);
            }

            TempData["Success"] = "Loan issued successfully.";
            return RedirectToAction(nameof(Index));
        }

        // ── Return a book ──────────────────────────────────────────

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Return(int id)
        {
            var (success, error) = await _loanService.ReturnBookAsync(id);

            if (!success)
                TempData["Error"] = error;
            else
                TempData["Success"] = "Book returned successfully.";

            return RedirectToAction(nameof(Index));
        }

        // ── Helper: populate book & member dropdowns ───────────────

        private async Task PopulateLoanDropdowns(LoanViewModel model)
        {
            var books   = await _bookService.GetBooksAsync(null, null, false, 1, 1000);
            var members = await _memberService.GetMembersAsync(null, null, false, 1, 1000);

            model.AvailableBooks   = books.Items.Where(b => b.AvailableCopies > 0);
            model.AvailableMembers = members.Items;
        }
    }
}
