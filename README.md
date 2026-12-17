# Course Registration Management System (ASP.NET Core MVC)

A full-stack **ASP.NET Core 8.0 MVC** academic course registration platform built with **C#**, **SQL Server**, **Entity Framework Core**, **ASP.NET Core Identity**, and **Razor + Bootstrap 5**.

---

## Technology Stack
- **Architecture:** ASP.NET Core 8.0 MVC (`Controllers`, `Models`, `ViewModels`, `Views`, `Services`, `Data`)
- **Language:** C# (.NET 8)
- **Database:** SQL Server / SQL Server LocalDB
- **ORM:** Entity Framework Core 8 (`ApplicationDbContext : IdentityDbContext<ApplicationUser>`)
- **Frontend:** Razor Views (`.cshtml`) + Bootstrap 5.3 + Bootstrap Icons + jQuery Unobtrusive Validation
- **Authentication:** ASP.NET Core Identity (`Admin` and `Student` roles)

---

## Key Features Implemented
1. **Public Catalog, Programs & Promotions:**
   - Visitors can browse all courses, inspect included program modules/subjects, see **20% seasonal tuition discount banners**, and explore **Free Skill Courses** (Computer Basics: Word/Excel/PowerPoint & Practical English).
   - Study schedule filters allow choosing preferred class times: **Mon–Fri (Morning / Afternoon / Evening)** and **Weekend (Sat–Sun)**.
2. **Automatic Server-Generated IDs:**
   - **Student IDs** (`STU-YYYY-NNN`) and **Teacher IDs** (`TCH-NNN`) are generated strictly on the server with no manual ID entry required.
3. **University Office Physical ID Verification & Account Office Tuition Confirmation:**
   - Online student registrations submit real personal details (legal name, National ID / Passport #, gender, DOB, residential address) in **Pending** status and alert Administration.
   - Administrators verify physical ID at the University Office before approving student accounts.
   - Paid courses require **University Account Office receipt confirmation** before an enrollment can be approved.
4. **Full Admin CRUD + Cover Picture Upload:**
   - Manage Departments (with class count, teachers, enrolled students, and available seats), Courses (with local **course cover picture upload**), Teachers, Classrooms, Students, Enrollments, and Discount Promotions.
   - Automatically seeds **30+ students per course** on first launch.

---

## Run Locally on Your Computer

### Prerequisites
- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **SQL Server LocalDB** (installed automatically with Visual Studio 2022) or **SQL Server Express / Developer**
- Visual Studio 2022 or VS Code

### Option A: Visual Studio 2022
1. Unzip the exported folder and double-click `CourseRegistrationSystem.sln`.
2. Verify `appsettings.json` points to your SQL Server instance (`Server=(localdb)\\mssqllocaldb;Database=CourseRegistrationDb;...` works out of the box with Visual Studio).
3. Press **F5** (or **Ctrl + F5**) — the database schema and full seed data initialize automatically on startup!

### Option B: Command Line (`dotnet` CLI)
```bash
cd CourseRegistrationSystem
dotnet restore

# Optional: create & apply an EF Core migration if using migrations workflow
dotnet ef migrations add InitialCreate
dotnet ef database update

# Run the application (auto-seeds SQL Server on first run)
dotnet run
```
Open `https://localhost:7145` or `http://localhost:5145` in your browser.

---

## Using Oracle Database (Optional)
SQL Server LocalDB is enabled by default. If you prefer **Oracle Database (19c / 21c / 23ai XE or Free)**:
1. Open `Database/oracle_create_tables.sql` in **Oracle SQL Developer**, **SQLcl**, or **SQL*Plus** and execute it against your Oracle schema to create all 18 tables, foreign keys, and indexes.
2. In `appsettings.json`, change `"DatabaseProvider": "SqlServer"` to `"DatabaseProvider": "Oracle"` and set your Oracle connection string under `"OracleConnection"`.
3. Run `dotnet restore` and `dotnet run` — `Oracle.EntityFrameworkCore` connects to your Oracle database and seeds departments, courses, and demo accounts automatically.

---

## Seeded Demo Accounts
- **Admin:** `admin@university.edu` / `Admin@123`
- **Student:** `student@university.edu` / `Student@123`

---

## Push to GitHub
```bash
git init
git add .
git commit -m "Initial commit: ASP.NET Core MVC Course Registration Management System"
git branch -M main
git remote add origin https://github.com/<your-username>/<your-repo-name>.git
git push -u origin main
```
