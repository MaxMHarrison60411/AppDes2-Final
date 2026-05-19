using System.ComponentModel.DataAnnotations;

namespace LibraryMS.Models
{
    /// <summary>
    /// Represents a book borrowing transaction between a Member and a Book.
    /// Tracks due dates, returns, and fines.
    /// </summary>
    public enum LoanStatus
    {
        Active,
        Returned,
        Overdue,
        Lost
    }

    public class Loan
    {
        public int Id { get; set; }

        [Required]
        public int BookId { get; set; }

        [Required]
        public int MemberId { get; set; }

        [Display(Name = "Loan Date")]
        public DateTime LoanDate { get; set; } = DateTime.UtcNow;

        [Required]
        [Display(Name = "Due Date")]
        public DateTime DueDate { get; set; }

        [Display(Name = "Return Date")]
        public DateTime? ReturnDate { get; set; }

        public LoanStatus Status { get; set; } = LoanStatus.Active;

        [StringLength(500)]
        public string? Notes { get; set; }

        [Display(Name = "Fine ($)")]
        [Range(0, 10000)]
        public decimal? Fine { get; set; }

        // Navigation properties
        public virtual Book   Book   { get; set; } = null!;
        public virtual Member Member { get; set; } = null!;

        /// <summary>Returns true when overdue and not yet returned.</summary>
        public bool IsOverdue => Status == LoanStatus.Active && DueDate < DateTime.UtcNow;
    }
}
