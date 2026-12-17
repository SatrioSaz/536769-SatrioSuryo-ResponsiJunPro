# Developer Team Performance Tracker

UGM IT Junior Project – Practical Exam 2 (Case Study).
A WinForms (C#) desktop app over PostgreSQL that manages developers and their
projects, and computes each developer's **Performance Score** and **Total Salary**
on the fly (never stored in the database).

## What it does

**Part A**
- View / Add / Edit / Delete developers (CRUD) against PostgreSQL.
- Grid shows: Name, Project, Contract Status, Features, Bugs.
- Projects are fixed (seeded) exactly as in Figure 2.
- OOP: encapsulation + inheritance (`Developer` base, two subclasses).

**Part B (Challenge)**
- Computes and displays **SCORE** and **TOTAL SALARY** columns live.
- Abstraction + inheritance + polymorphism: `abstract class Developer`,
  `FulltimeDeveloper`, `FreelanceDeveloper`; the UI calls `Score` /
  `TotalSalary` polymorphically.
- Budget guard: INSERT / UPDATE are blocked if they would push a project's
  committed salary over its budget.
- 3 PostgreSQL functions (`fn_get_projects`, `fn_get_developers`,
  `fn_project_committed_salary`) so raw SQL queries aren't embedded for reads.

### Formulas
| | Fulltime | Freelance |
|---|---|---|
| Base salary | Rp 5,000,000 | none |
| Score | `10·Features − 5·Bugs` (min 0) | `100·(1 − 2·Bugs / (3·Features))` (min 0) |
| Total salary | `Base + Score·Rp20,000` | `Features · rate` where rate = 500k (Score≥80), 400k (50≤Score<80), 250k (Score<50) |

## Setup

1. **Create the database and schema** (needs PostgreSQL running):
   ```
   createdb devtracker
   psql -U postgres -d devtracker -f database/setup.sql
   ```
   Or open `database/setup.sql` in pgAdmin's Query Tool on the `devtracker` DB and run it.

2. **Set your connection string** in `appsettings.txt` (copied next to the .exe on build):
   ```
   Host=localhost;Port=5432;Database=devtracker;Username=postgres;Password=YOURPASS
   ```

3. **Run** (Windows):
   ```
   dotnet run
   ```

## Project layout
```
DevTeamPerformanceTracker.csproj   project + Npgsql reference
Program.cs                         entry point, connection check
MainForm.cs                        UI + CRUD + budget guard (Figure 3 layout)
Models/
  Project.cs                       encapsulated project entity
  Developer.cs                     abstract base (abstraction/encapsulation + factory)
  FulltimeDeveloper.cs             inheritance + polymorphic Score/TotalSalary
  FreelanceDeveloper.cs            inheritance + polymorphic Score/TotalSalary
Data/
  DeveloperRepository.cs           all DB access (reads via SQL functions)
database/
  setup.sql                        schema + seed (5+ devs, 5 projects) + 3 functions
appsettings.txt                    connection string
```

## Verified against the wireframe sample (Figure 3)
- Budi (fulltime, 10 features, 2 bugs) → Score 90, Total Salary 6,800,000 ✓
- Siti (freelance, 5 features, 1 bug) → Score ≈87, Total Salary 2,500,000 ✓
