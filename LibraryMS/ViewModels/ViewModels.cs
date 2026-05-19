using System.ComponentModel.DataAnnotations;

namespace LibraryMS.ViewModels
{
    // ─────────────────────────────────────────────
    //  AUTH VIEW MODELS
    // ─────────────────────────────────────────────

    public class LoginViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Remember Me")]
        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required]
        [StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        [StringLength(100, MinimumLength = 8)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;

        [Required]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Passwords do not match.")]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // ─────────────────────────────────────────────
    //  BOOK VIEW MODEL  (Create / Edit)
    // ─────────────────────────────────────────────

    public class BookViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [StringLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Author is required.")]
        [StringLength(200)]
        public string Author { get; set; } = string.Empty;

        [Required(ErrorMessage = "ISBN is required.")]
        [StringLength(13, MinimumLength = 10)]
        public string ISBN { get; set; } = string.Empty;

        [Required]
        public string Genre { get; set; } = string.Empty;

        [Required]
        [Range(1000, 2100)]
        [Display(Name = "Published Year")]
        public int PublishedYear { get; set; } = DateTime.Now.Year;

        [Required]
        [Range(1, 10000)]
        [Display(Name = "Total Copies")]
        public int TotalCopies { get; set; } = 1;

        [StringLength(2000)]
        public string? Description { get; set; }

        // File upload fields
        [Display(Name = "Cover Image")]
        public IFormFile? CoverImage { get; set; }
        public string? ExistingCoverImagePath { get; set; }

        [Display(Name = "Book File (PDF/EPUB)")]
        public IFormFile? BookFile { get; set; }
        public string? ExistingFilePath { get; set; }
    }

    // ─────────────────────────────────────────────
    //  MEMBER VIEW MODEL
    // ─────────────────────────────────────────────

    public class MemberViewModel
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "First Name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(100)]
        [Display(Name = "Last Name")]
        public string LastName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Phone]
        [StringLength(20)]
        public string? Phone { get; set; }

        [StringLength(500)]
        public string? Address { get; set; }
    }

    // ─────────────────────────────────────────────
    //  LOAN VIEW MODEL
    // ─────────────────────────────────────────────

    public class LoanViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please select a book.")]
        [Display(Name = "Book")]
        public int BookId { get; set; }

        [Required(ErrorMessage = "Please select a member.")]
        [Display(Name = "Member")]
        public int MemberId { get; set; }

        [Required]
        [Display(Name = "Due Date")]
        [DataType(DataType.Date)]
        public DateTime DueDate { get; set; } = DateTime.Now.AddDays(14);

        [StringLength(500)]
        public string? Notes { get; set; }

        // Used in dropdown lists
        public IEnumerable<LibraryMS.Models.Book>?   AvailableBooks   { get; set; }
        public IEnumerable<LibraryMS.Models.Member>? AvailableMembers { get; set; }
    }

    // ─────────────────────────────────────────────
    //  ADMIN DASHBOARD VIEW MODEL
    // ─────────────────────────────────────────────

    public class DashboardViewModel
    {
        public int TotalBooks     { get; set; }
        public int TotalMembers   { get; set; }
        public int ActiveLoans    { get; set; }
        public int OverdueLoans   { get; set; }
        public int TotalUsers     { get; set; }
    }

    // ─────────────────────────────────────────────
    //  PAGINATION HELPER
    // ─────────────────────────────────────────────

    /// <summary>
    /// Generic paged list for passing pagination data to views.
    /// </summary>
    public class PaginatedList<T>
    {
        public List<T> Items       { get; set; } = new();
        public int     TotalCount  { get; set; }
        public int     CurrentPage { get; set; }
        public int     PageSize    { get; set; }
        public int     TotalPages  => (int)Math.Ceiling(TotalCount / (double)PageSize);
        public bool    HasPrevious => CurrentPage > 1;
        public bool    HasNext     => CurrentPage < TotalPages;
    }
}
