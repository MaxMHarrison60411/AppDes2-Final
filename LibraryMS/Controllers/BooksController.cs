using LibraryMS.Models;
using LibraryMS.Services;
using LibraryMS.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibraryMS.Controllers
{
    /// <summary>
    /// Books controller — full CRUD with search, sort, pagination, and file uploads.
    /// Read operations: all authenticated users.
    /// Write operations: Admin and SuperAdmin only.
    /// Delete: SuperAdmin only.
    /// </summary>
    [Authorize]
    public class BooksController : Controller
    {
        private readonly IBookService _bookService;
        private readonly IFileService _fileService;
        private const int PageSize = 10;

        public BooksController(IBookService bookService, IFileService fileService)
        {
            _bookService = bookService;
            _fileService = fileService;
        }

        // ── INDEX  (Search / Sort / Paginate) ─────────────────────

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search, string? sortBy, bool sortDesc = false, int page = 1)
        {
            var result = await _bookService.GetBooksAsync(search, sortBy, sortDesc, page, PageSize);

            // Pass query state to view for maintaining URL params in pagination links
            ViewBag.Search   = search;
            ViewBag.SortBy   = sortBy;
            ViewBag.SortDesc = sortDesc;

            return View(result);
        }

        // ── DETAILS ────────────────────────────────────────────────

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var book = await _bookService.GetByIdAsync(id);
            if (book == null) return NotFound();
            return View(book);
        }

        // ── CREATE ─────────────────────────────────────────────────

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public IActionResult Create() => View(new BookViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Create(BookViewModel model)
        {
            // Server-side: ISBN uniqueness check (beyond data annotations)
            if (await _bookService.IsbnExistsAsync(model.ISBN))
                ModelState.AddModelError("ISBN", "A book with this ISBN already exists.");

            // Server-side: validate cover image type
            if (model.CoverImage != null)
            {
                var allowed = new[] { "image/jpeg", "image/png", "image/webp" };
                if (!allowed.Contains(model.CoverImage.ContentType))
                    ModelState.AddModelError("CoverImage", "Cover must be JPEG, PNG, or WebP.");
            }

            // Server-side: validate book file type
            if (model.BookFile != null)
            {
                var allowed = new[] { "application/pdf", "application/epub+zip" };
                if (!allowed.Contains(model.BookFile.ContentType))
                    ModelState.AddModelError("BookFile", "Book file must be PDF or EPUB.");
            }

            if (!ModelState.IsValid) return View(model);

            var book = new Book
            {
                Title         = model.Title,
                Author        = model.Author,
                ISBN          = model.ISBN,
                Genre         = model.Genre,
                PublishedYear = model.PublishedYear,
                TotalCopies   = model.TotalCopies,
                Description   = model.Description
            };

            // Save uploaded files
            if (model.CoverImage != null)
                book.CoverImagePath = await _fileService.SaveFileAsync(model.CoverImage, "covers");

            if (model.BookFile != null)
                book.FilePath = await _fileService.SaveFileAsync(model.BookFile, "books");

            await _bookService.CreateAsync(book);
            TempData["Success"] = $"'{book.Title}' has been added to the catalogue.";
            return RedirectToAction(nameof(Index));
        }

        // ── EDIT ───────────────────────────────────────────────────

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var book = await _bookService.GetByIdAsync(id);
            if (book == null) return NotFound();

            // Map domain model → view model
            var model = new BookViewModel
            {
                Id                    = book.Id,
                Title                 = book.Title,
                Author                = book.Author,
                ISBN                  = book.ISBN,
                Genre                 = book.Genre,
                PublishedYear         = book.PublishedYear,
                TotalCopies           = book.TotalCopies,
                Description           = book.Description,
                ExistingCoverImagePath = book.CoverImagePath,
                ExistingFilePath      = book.FilePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Edit(int id, BookViewModel model)
        {
            if (id != model.Id) return BadRequest();

            // Server-side: ISBN uniqueness (excluding current record)
            if (await _bookService.IsbnExistsAsync(model.ISBN, excludeId: id))
                ModelState.AddModelError("ISBN", "A book with this ISBN already exists.");

            if (!ModelState.IsValid) return View(model);

            var book = await _bookService.GetByIdAsync(id);
            if (book == null) return NotFound();

            // Update scalar fields
            book.Title         = model.Title;
            book.Author        = model.Author;
            book.ISBN          = model.ISBN;
            book.Genre         = model.Genre;
            book.PublishedYear = model.PublishedYear;
            book.TotalCopies   = model.TotalCopies;
            book.Description   = model.Description;

            // Replace cover image if a new one was uploaded
            if (model.CoverImage != null)
            {
                if (book.CoverImagePath != null)
                    _fileService.DeleteFile(book.CoverImagePath);  // Remove old file
                book.CoverImagePath = await _fileService.SaveFileAsync(model.CoverImage, "covers");
            }

            // Replace book file if a new one was uploaded
            if (model.BookFile != null)
            {
                if (book.FilePath != null)
                    _fileService.DeleteFile(book.FilePath);
                book.FilePath = await _fileService.SaveFileAsync(model.BookFile, "books");
            }

            await _bookService.UpdateAsync(book);
            TempData["Success"] = $"'{book.Title}' has been updated.";
            return RedirectToAction(nameof(Index));
        }

        // ── DELETE ─────────────────────────────────────────────────

        [HttpGet]
        [Authorize(Roles = "SuperAdmin,Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var book = await _bookService.GetByIdAsync(id);
            if (book == null) return NotFound();
            return View(book);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "SuperAdmin")]  // Only SuperAdmin can permanently (soft) delete
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _bookService.SoftDeleteAsync(id);
            TempData["Success"] = "Book removed from catalogue.";
            return RedirectToAction(nameof(Index));
        }
    }
}
