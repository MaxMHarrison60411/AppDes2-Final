using LibraryMS.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LibraryMS.Data
{
    /// <summary>
    /// Main EF Core context — extends IdentityDbContext to include
    /// ASP.NET Identity tables alongside our domain tables.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Domain DbSets
        public DbSet<Book>   Books   { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<Loan>   Loans   { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Must call base for Identity tables

            // ── Book ──────────────────────────────────────────
            builder.Entity<Book>(entity =>
            {
                entity.ToTable("Books");
                entity.HasKey(b => b.Id);
                entity.HasIndex(b => b.ISBN).IsUnique();          // ISBN must be globally unique
                entity.Property(b => b.Title).IsRequired().HasMaxLength(200);
                entity.Property(b => b.Author).IsRequired().HasMaxLength(200);
                entity.Property(b => b.Genre).IsRequired().HasMaxLength(100);
                entity.Property(b => b.Description).HasMaxLength(2000);
            });

            // ── Member ────────────────────────────────────────
            builder.Entity<Member>(entity =>
            {
                entity.ToTable("Members");
                entity.HasKey(m => m.Id);
                entity.HasIndex(m => m.Email).IsUnique();
                entity.HasIndex(m => m.MembershipNumber).IsUnique();
                entity.Property(m => m.Email).IsRequired().HasMaxLength(200);
                entity.Property(m => m.FirstName).IsRequired().HasMaxLength(100);
                entity.Property(m => m.LastName).IsRequired().HasMaxLength(100);
            });

            // ── Loan ──────────────────────────────────────────
            builder.Entity<Loan>(entity =>
            {
                entity.ToTable("Loans");
                entity.HasKey(l => l.Id);

                // Book → Loans: restrict delete so we keep loan history
                entity.HasOne(l => l.Book)
                      .WithMany(b => b.Loans)
                      .HasForeignKey(l => l.BookId)
                      .OnDelete(DeleteBehavior.Restrict);

                // Member → Loans: same
                entity.HasOne(l => l.Member)
                      .WithMany(m => m.Loans)
                      .HasForeignKey(l => l.MemberId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.Property(l => l.Fine).HasColumnType("decimal(10,2)");
            });
        }
    }
}
