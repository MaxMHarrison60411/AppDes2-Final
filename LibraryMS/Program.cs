using LibraryMS.Data;
using LibraryMS.Models;
using LibraryMS.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── 1. DATABASE ────────────────────────────────────────────────────
// Connection string stored in appsettings.json (never hard-code credentials)
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions => sqlOptions.EnableRetryOnFailure()  // Auto-retry on transient failures
    ));

// ── 2. IDENTITY (Auth + Roles) ─────────────────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Password policy
    options.Password.RequireDigit           = true;
    options.Password.RequiredLength         = 8;
    options.Password.RequireNonAlphanumeric = true;
    options.Password.RequireUppercase       = true;
    options.Password.RequireLowercase       = true;

    // Lockout policy — prevents brute-force attacks
    options.Lockout.DefaultLockoutTimeSpan  = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
    options.Lockout.AllowedForNewUsers      = true;

    // Username settings
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// ── 3. COOKIE SETTINGS ─────────────────────────────────────────────
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath          = "/Account/Login";
    options.AccessDeniedPath   = "/Account/AccessDenied";
    options.ExpireTimeSpan     = TimeSpan.FromHours(8);
    options.SlidingExpiration  = true;
    options.Cookie.HttpOnly    = true;           // XSS protection
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;  // HTTPS only
    options.Cookie.SameSite    = SameSiteMode.Strict;         // CSRF protection
});

// ── 4. DEPENDENCY INJECTION (Services) ────────────────────────────
builder.Services.AddScoped<IBookService,   BookService>();
builder.Services.AddScoped<IMemberService, MemberService>();
builder.Services.AddScoped<ILoanService,   LoanService>();
builder.Services.AddScoped<IFileService,   FileService>();

// ── 5. MVC ─────────────────────────────────────────────────────────
builder.Services.AddControllersWithViews();

var app = builder.Build();

// ── 6. SEED DATABASE ───────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    // Run EF migrations automatically on startup
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();

    // Seed roles and default admin accounts
    await SeedData.InitializeAsync(scope.ServiceProvider);
}

// ── 7. MIDDLEWARE PIPELINE ─────────────────────────────────────────
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();  // HTTP Strict Transport Security
}

app.UseHttpsRedirection();   // Redirect HTTP → HTTPS
app.UseStaticFiles();        // Serve wwwroot files
app.UseRouting();
app.UseAuthentication();     // ← Must come before Authorization
app.UseAuthorization();

// Default MVC route
app.MapControllerRoute(
    name:    "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
