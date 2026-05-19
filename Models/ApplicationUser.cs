using Microsoft.AspNetCore.Identity;

namespace LibraryMS.Models
{
    /// <summary>
    /// Extended Identity user with additional profile fields.
    /// Inherits authentication/authorization from IdentityUser.
    /// </summary>
    public class ApplicationUser : IdentityUser
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName  { get; set; } = string.Empty;

        // Computed full name — never stored in DB
        public string FullName => $"{FirstName} {LastName}".Trim();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public bool     IsActive  { get; set; } = true;
    }
}
