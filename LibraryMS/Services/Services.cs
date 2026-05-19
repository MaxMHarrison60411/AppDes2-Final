using LibraryMS.Data;
using LibraryMS.Models;
using LibraryMS.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Services
{
    // ═══════════════════════════════════════════════════════════════
    //  FILE SERVICE
    // ═══════════════════════════════════════════════════════════════

    public interface IFileService
    {
        Task<string> SaveFileAsync(IFormFile file, string folder);
        void DeleteFile(string relativePath);
    }

    public class FileService : IFileService
    {
        private readonly IWebHostEnvironment _env;

        // Allowed MIME types for each folder (security: whitelist approach)
        private static readonly Dictionary<string, string[]> _allowedTypes = new()
        {
            ["covers"] = new[] { "image/jpeg", "image/png", "image/webp", "image/gif" },
            ["books"]  = new[] { "application/pdf", "application/epub+zip" },
        };

        private const long MaxFileSize = 50 * 1024 * 1024; // 50 MB

        public FileService(IWebHostEnvironment env) => _env = env;

        public async Task<string> SaveFileAsync(IFormFile file, string folder)
        {
            // Validate size
            if (file.Length > MaxFileSize)
                throw new InvalidOperationException("File exceeds 50 MB limit.");

            // Validate content type
            if (_allowedTypes.TryGetValue(folder, out var allowed) &&
                !allowed.Contains(file.ContentType))
                throw new InvalidOperationException($"File type '{file.ContentType}' is not permitted.");

            // Build a unique, safe filename — never trust the original name
            var ext      = Path.GetExtension(file.FileName).ToLowerInvariant();
            var safeName = $"{Guid.NewGuid()}{ext}";
            var dir      = Path.Combine(_env.WebRootPath, "uploads", folder);

            Directory.CreateDirectory(dir);

            var fullPath = Path.Combine(dir, safeName);
            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            // Return relative web path
            return $"/uploads/{folder}/{safeName}";
        }

        public void DeleteFile(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath)) return;
            var full = Path.Combine(_env.WebRootPath, relativePath.TrimStart('/'));
            if (File.Exists(full)) File.Delete(full);
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  BOOK SERVICE
    // ═══════════════════════════════════════════════════════════════

    public interface IBookService
    {
        Task<PaginatedList<Book>> GetBooksAsync(
            string? search, string? sortBy, bool sortDesc, int page, int pageSize);
        Task<Book?> GetByIdAsync(int id);
        Task CreateAsync(Book book);
        Task UpdateAsync(Book book);
        Task SoftDeleteAsync(int id);
        Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null);
    }

    public class BookService : IBookService
    {
        private readonly ApplicationDbContext _db;

        public BookService(ApplicationDbContext db) => _db = db;

        public async Task<PaginatedList<Book>> GetBooksAsync(
            string? search, string? sortBy, bool sortDesc, int page, int pageSize)
        {
            var query = _db.Books.Where(b => b.IsActive).AsQueryable();

            // ── Search ────────────────────────────────────────
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower();
                query = query.Where(b =>
                    b.Title.ToLower().Contains(term) ||
                    b.Author.ToLower().Contains(term) ||
                    b.ISBN.ToLower().Contains(term)   ||
                    b.Genre.ToLower().Contains(term));
            }

            // ── Sort ──────────────────────────────────────────
            query = sortBy switch
            {
                "author"    => sortDesc ? query.OrderByDescending(b => b.Author)         : query.OrderBy(b => b.Author),
                "year"      => sortDesc ? query.OrderByDescending(b => b.PublishedYear)  : query.OrderBy(b => b.PublishedYear),
                "available" => sortDesc ? query.OrderByDescending(b => b.AvailableCopies): query.OrderBy(b => b.AvailableCopies),
                "genre"     => sortDesc ? query.OrderByDescending(b => b.Genre)          : query.OrderBy(b => b.Genre),
                _           => sortDesc ? query.OrderByDescending(b => b.Title)          : query.OrderBy(b => b.Title)
            };

            // ── Paginate ──────────────────────────────────────
            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PaginatedList<Book>
            {
                Items       = items,
                TotalCount  = total,
                CurrentPage = page,
                PageSize    = pageSize
            };
        }

        public Task<Book?> GetByIdAsync(int id) =>
            _db.Books.FirstOrDefaultAsync(b => b.Id == id && b.IsActive);

        public async Task CreateAsync(Book book)
        {
            book.AvailableCopies = book.TotalCopies;  // All copies available on creation
            _db.Books.Add(book);
            await _db.SaveChangesAsync();
        }

        public async Task UpdateAsync(Book book)
        {
            book.UpdatedAt = DateTime.UtcNow;
            _db.Books.Update(book);
            await _db.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var book = await _db.Books.FindAsync(id);
            if (book == null) return;
            book.IsActive = false;   // Soft delete: keeps history intact
            await _db.SaveChangesAsync();
        }

        public async Task<bool> IsbnExistsAsync(string isbn, int? excludeId = null)
        {
            var q = _db.Books.Where(b => b.ISBN == isbn && b.IsActive);
            if (excludeId.HasValue) q = q.Where(b => b.Id != excludeId.Value);
            return await q.AnyAsync();
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  MEMBER SERVICE
    // ═══════════════════════════════════════════════════════════════

    public interface IMemberService
    {
        Task<PaginatedList<Member>> GetMembersAsync(
            string? search, string? sortBy, bool sortDesc, int page, int pageSize);
        Task<Member?> GetByIdAsync(int id);
        Task<Member>  CreateAsync(Member member);
        Task UpdateAsync(Member member);
        Task SoftDeleteAsync(int id);
        Task<bool> EmailExistsAsync(string email, int? excludeId = null);
    }

    public class MemberService : IMemberService
    {
        private readonly ApplicationDbContext _db;
        public MemberService(ApplicationDbContext db) => _db = db;

        public async Task<PaginatedList<Member>> GetMembersAsync(
            string? search, string? sortBy, bool sortDesc, int page, int pageSize)
        {
            var query = _db.Members.Where(m => m.IsActive).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower();
                query = query.Where(m =>
                    m.FirstName.ToLower().Contains(term) ||
                    m.LastName.ToLower().Contains(term)  ||
                    m.Email.ToLower().Contains(term)     ||
                    m.MembershipNumber.ToLower().Contains(term));
            }

            query = sortBy switch
            {
                "lastname" => sortDesc ? query.OrderByDescending(m => m.LastName)  : query.OrderBy(m => m.LastName),
                "email"    => sortDesc ? query.OrderByDescending(m => m.Email)     : query.OrderBy(m => m.Email),
                "since"    => sortDesc ? query.OrderByDescending(m => m.MemberSince): query.OrderBy(m => m.MemberSince),
                _          => sortDesc ? query.OrderByDescending(m => m.FirstName) : query.OrderBy(m => m.FirstName)
            };

            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PaginatedList<Member>
            { Items = items, TotalCount = total, CurrentPage = page, PageSize = pageSize };
        }

        public Task<Member?> GetByIdAsync(int id) =>
            _db.Members.FirstOrDefaultAsync(m => m.Id == id && m.IsActive);

        public async Task<Member> CreateAsync(Member member)
        {
            // Generate unique membership number: LIB + timestamp
            member.MembershipNumber = $"LIB{DateTime.UtcNow:yyyyMMddHHmmss}";
            _db.Members.Add(member);
            await _db.SaveChangesAsync();
            return member;
        }

        public async Task UpdateAsync(Member member)
        {
            _db.Members.Update(member);
            await _db.SaveChangesAsync();
        }

        public async Task SoftDeleteAsync(int id)
        {
            var m = await _db.Members.FindAsync(id);
            if (m == null) return;
            m.IsActive = false;
            await _db.SaveChangesAsync();
        }

        public async Task<bool> EmailExistsAsync(string email, int? excludeId = null)
        {
            var q = _db.Members.Where(m => m.Email == email && m.IsActive);
            if (excludeId.HasValue) q = q.Where(m => m.Id != excludeId.Value);
            return await q.AnyAsync();
        }
    }

    // ═══════════════════════════════════════════════════════════════
    //  LOAN SERVICE
    // ═══════════════════════════════════════════════════════════════

    public interface ILoanService
    {
        Task<PaginatedList<Loan>> GetLoansAsync(
            string? search, string? filter, int page, int pageSize);
        Task<Loan?> GetByIdAsync(int id);
        Task<(bool Success, string Error)> CreateAsync(int bookId, int memberId, DateTime dueDate, string? notes);
        Task<(bool Success, string Error)> ReturnBookAsync(int loanId);
        Task MarkOverdueAsync();
    }

    public class LoanService : ILoanService
    {
        private readonly ApplicationDbContext _db;
        public LoanService(ApplicationDbContext db) => _db = db;

        public async Task<PaginatedList<Loan>> GetLoansAsync(
            string? search, string? filter, int page, int pageSize)
        {
            var query = _db.Loans
                .Include(l => l.Book)
                .Include(l => l.Member)
                .AsQueryable();

            // Filter by status
            if (!string.IsNullOrWhiteSpace(filter) && Enum.TryParse<LoanStatus>(filter, out var status))
                query = query.Where(l => l.Status == status);

            // Search by member name or book title
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower();
                query = query.Where(l =>
                    l.Book.Title.ToLower().Contains(term)      ||
                    l.Member.FirstName.ToLower().Contains(term)||
                    l.Member.LastName.ToLower().Contains(term));
            }

            query = query.OrderByDescending(l => l.LoanDate);

            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();

            return new PaginatedList<Loan>
            { Items = items, TotalCount = total, CurrentPage = page, PageSize = pageSize };
        }

        public Task<Loan?> GetByIdAsync(int id) =>
            _db.Loans.Include(l => l.Book).Include(l => l.Member)
                     .FirstOrDefaultAsync(l => l.Id == id);

        public async Task<(bool Success, string Error)> CreateAsync(
            int bookId, int memberId, DateTime dueDate, string? notes)
        {
            var book = await _db.Books.FindAsync(bookId);
            if (book == null || book.AvailableCopies < 1)
                return (false, "No available copies for this book.");

            var loan = new Loan
            {
                BookId   = bookId,
                MemberId = memberId,
                DueDate  = dueDate,
                Notes    = notes,
                Status   = LoanStatus.Active
            };

            book.AvailableCopies--;     // Decrement available stock
            _db.Loans.Add(loan);
            await _db.SaveChangesAsync();
            return (true, string.Empty);
        }

        public async Task<(bool Success, string Error)> ReturnBookAsync(int loanId)
        {
            var loan = await _db.Loans.Include(l => l.Book).FirstOrDefaultAsync(l => l.Id == loanId);
            if (loan == null) return (false, "Loan not found.");
            if (loan.Status == LoanStatus.Returned) return (false, "Book already returned.");

            loan.ReturnDate = DateTime.UtcNow;
            loan.Status     = LoanStatus.Returned;

            // Calculate fine: $0.50 per overdue day
            if (loan.ReturnDate > loan.DueDate)
            {
                var days  = (loan.ReturnDate.Value - loan.DueDate).Days;
                loan.Fine = days * 0.50m;
            }

            loan.Book.AvailableCopies++;   // Return copy to stock
            await _db.SaveChangesAsync();
            return (true, string.Empty);
        }

        /// <summary>Called by a background job or on app start to flag overdue loans.</summary>
        public async Task MarkOverdueAsync()
        {
            var overdue = await _db.Loans
                .Where(l => l.Status == LoanStatus.Active && l.DueDate < DateTime.UtcNow)
                .ToListAsync();

            foreach (var l in overdue)
                l.Status = LoanStatus.Overdue;

            await _db.SaveChangesAsync();
        }
    }
}
