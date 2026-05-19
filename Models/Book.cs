using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models
{
    /// <summary>
    /// Represents a book in the library catalogue.
    /// Supports soft-delete via IsActive flag.
    /// </summary>
    public class Book
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Title is required.")]
        [StringLength(200, ErrorMessage = "Title cannot exceed 200 characters.")]
        public string Title { get; set; } = string.Empty;

        [Required(ErrorMessage = "Author is required.")]
        [StringLength(200)]
        public string Author { get; set; } = string.Empty;

        [Required(ErrorMessage = "ISBN is required.")]
        [StringLength(13, MinimumLength = 10, ErrorMessage = "ISBN must be 10–13 characters.")]
        public string ISBN { get; set; } = string.Empty;

        [Required(ErrorMessage = "Genre is required.")]
        [StringLength(100)]
        public string Genre { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Published Year")]
        [Range(1000, 2100, ErrorMessage = "Enter a valid year.")]
        public int PublishedYear { get; set; }

        [Required]
        [Display(Name = "Total Copies")]
        [Range(1, 10000, ErrorMessage = "Must have at least 1 copy.")]
        public int TotalCopies { get; set; }

        [Display(Name = "Available Copies")]
        public int AvailableCopies { get; set; }

        [StringLength(2000)]
        public string? Description { get; set; }

        // Stored as relative path, e.g. /uploads/covers/abc.jpg
        [Display(Name = "Cover Image")]
        public string? CoverImagePath { get; set; }

        // PDF or e-book file path
        [Display(Name = "Book File")]
        public string? FilePath { get; set; }

        public DateTime CreatedAt  { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt  { get; set; } = DateTime.UtcNow;
        public bool     IsActive   { get; set; } = true;

        // Navigation property
        public virtual ICollection<Loan> Loans { get; set; } = new List<Loan>();
    }
}
