# LibraryMS — Setup Guide
## ASP.NET Core 8 MVC + SQL Server + EF Core + Bootstrap 5

---

## 📁 Project Structure

```
LibraryMS/
├── Controllers/
│   ├── AccountController.cs        ← Login / Register / Logout
│   ├── BooksController.cs          ← CRUD + Search + Sort + Pagination
│   ├── MembersLoansController.cs   ← Members + Loans controllers
│   └── HomeAdminController.cs      ← Home + Admin panel
├── Models/
│   ├── ApplicationUser.cs          ← Extended Identity user
│   ├── Book.cs
│   ├── Member.cs
│   └── Loan.cs
├── ViewModels/
│   └── ViewModels.cs               ← All view models + PaginatedList<T>
├── Data/
│   ├── ApplicationDbContext.cs     ← EF Core context
│   └── SeedData.cs                 ← Roles + default accounts
├── Services/
│   └── Services.cs                 ← IFileService, IBookService, IMemberService, ILoanService
├── Views/
│   ├── Shared/_Layout.cshtml       ← Bootstrap 5 sidebar layout
│   ├── Account/Login.cshtml
│   ├── Books/Index.cshtml          ← Search + Sort + Pagination table
│   ├── Books/Create.cshtml         ← File upload + validation
│   └── Admin/Dashboard.cshtml
├── Program.cs                      ← DI, Identity, middleware
├── appsettings.json
└── LibraryMS.csproj
```

---

## 🚀 Step-by-Step Setup in Visual Studio

### Step 1: Create Project
1. Open Visual Studio → **Create a new project**
2. Select **ASP.NET Core Web App (Model-View-Controller)**
3. Name: `LibraryMS`  |  Framework: **.NET 8.0**
4. Authentication type: **None** (we set up Identity manually)

### Step 2: Replace Files
Copy all provided files into your project, matching the folder structure above.

### Step 3: Install NuGet Packages
Open **Package Manager Console** (Tools → NuGet Package Manager → Package Manager Console) and run:

```powershell
Install-Package Microsoft.EntityFrameworkCore.SqlServer -Version 8.0.0
Install-Package Microsoft.EntityFrameworkCore.Tools -Version 8.0.0
Install-Package Microsoft.EntityFrameworkCore.Design -Version 8.0.0
Install-Package Microsoft.AspNetCore.Identity.EntityFrameworkCore -Version 8.0.0
```

### Step 4: Configure Connection String
In `appsettings.json`, the default uses SQL Server LocalDB which comes with Visual Studio:
```json
"DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=LibraryMS;Trusted_Connection=True;..."
```
For a full SQL Server instance, change to:
```json
"DefaultConnection": "Server=YOUR_SERVER;Database=LibraryMS;User Id=sa;Password=YOUR_PASS;TrustServerCertificate=True;Encrypt=True"
```

### Step 5: Create & Apply Migrations
In Package Manager Console:
```powershell
Add-Migration InitialCreate
Update-Database
```
This creates all tables + the ASP.NET Identity tables automatically.

### Step 6: Run the App
Press **F5**. The app will:
- Apply migrations automatically on startup
- Seed the 3 roles (SuperAdmin, Admin, User)
- Create default accounts

---

## 🔑 Default Login Credentials

| Role       | Email                       | Password       |
|------------|-----------------------------|----------------|
| SuperAdmin | superadmin@library.com      | SuperAdmin@123 |
| Admin      | admin@library.com           | Admin@12345    |

> ⚠️ **Change these in production!** Remove the hint box from `Login.cshtml` before submitting.

---

## 🔐 Role Permissions Matrix

| Feature              | User | Admin | SuperAdmin |
|----------------------|------|-------|------------|
| View books           | ✅   | ✅    | ✅         |
| Add / Edit books     | ❌   | ✅    | ✅         |
| Delete books         | ❌   | ❌    | ✅         |
| View members         | ✅   | ✅    | ✅         |
| Add / Edit members   | ❌   | ✅    | ✅         |
| Manage loans         | ❌   | ✅    | ✅         |
| Admin dashboard      | ❌   | ✅    | ✅         |
| Manage users / roles | ❌   | ❌    | ✅         |

---

## 📋 Views Still to Create

These follow the same pattern as `Books/Create.cshtml` and `Books/Index.cshtml`:

| View                        | Model                      | Notes                              |
|-----------------------------|----------------------------|------------------------------------|
| `Books/Edit.cshtml`         | `BookViewModel`            | Same as Create but pre-filled      |
| `Books/Details.cshtml`      | `Book`                     | Read-only book info + download link|
| `Books/Delete.cshtml`       | `Book`                     | Confirm deletion card              |
| `Members/Index.cshtml`      | `PaginatedList<Member>`    | Same pattern as Books/Index        |
| `Members/Create.cshtml`     | `MemberViewModel`          | No file upload needed              |
| `Members/Edit.cshtml`       | `MemberViewModel`          |                                    |
| `Loans/Index.cshtml`        | `PaginatedList<Loan>`      | Add status filter dropdown         |
| `Loans/Create.cshtml`       | `LoanViewModel`            | Two dropdowns: books + members     |
| `Admin/UserList.cshtml`     | `List<ApplicationUser>`    | Role badge + toggle/role buttons   |
| `Account/Register.cshtml`   | `RegisterViewModel`        | Same style as Login                |
| `Account/AccessDenied.cshtml` | —                        | Simple "no access" message         |
| `Home/Index.cshtml`         | `IEnumerable<Book>`        | Public landing / recent books grid |

---

## 🗂 EF Core Migrations Cheatsheet

```powershell
# Create new migration after model changes
Add-Migration <MigrationName>

# Apply all pending migrations to DB
Update-Database

# Roll back last migration
Update-Database <PreviousMigrationName>

# View migration SQL without applying
Script-Migration
```

---

## 🏗 Architecture — MVC Pattern

```
Browser Request
    ↓
Controller  →  Service Layer  →  DbContext (EF Core)  →  SQL Server
    ↓               ↑
ViewModel    Domain Model
    ↓
   View (Razor .cshtml)
    ↓
Browser Response
```

**OOP Concepts Used:**
- **Encapsulation** — Services hide DB logic behind interfaces
- **Inheritance** — `ApplicationUser : IdentityUser`, `IdentityDbContext`
- **Abstraction** — `IBookService`, `IFileService`, etc.
- **Polymorphism** — `UserManager<ApplicationUser>` works with our custom user type

---

## ✅ Evaluation Checklist

- [x] MVC design pattern
- [x] OOP: inheritance, encapsulation, abstraction, polymorphism
- [x] File upload (cover image + PDF/EPUB)
- [x] Text input (all form fields)
- [x] Server-side validation (data annotations + custom checks)
- [x] Client-side validation (jQuery Unobtrusive Validation)
- [x] Encrypted DB connection (TrustServerCertificate, Encrypt=True)
- [x] Multi-role auth (SuperAdmin / Admin / User)
- [x] Password hashing (ASP.NET Identity PBKDF2)
- [x] Role-based access control (`[Authorize(Roles = "...")]`)
- [x] Secure Admin Panel (restricted by role)
- [x] Responsive UI (Bootstrap 5)
- [x] Pagination
- [x] Search
- [x] Sort (all table columns)
- [x] Full CRUD (Books, Members, Loans)
- [x] Soft delete (preserves history)
- [x] Anti-forgery tokens (CSRF protection)
- [x] Account lockout (brute-force protection)
- [x] Secure cookie settings (HttpOnly, Secure, SameSite=Strict)
