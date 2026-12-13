# MindMoney

A local-first personal finance desktop application built with **WPF**, **.NET 10**, **EF Core** and **SQLite**.

MindMoney helps you record day-to-day transactions, plan monthly budgets, track savings goals, and understand your habits through a dashboard, reports and rule-based insights. Everything runs on your computer — there is no account, no cloud and no tracking.

---

## Features

### Dashboard
- Total balance across all accounts
- Monthly income, expenses and savings rate
- Cash-flow chart for the last six months
- Spending breakdown by category
- Budget watch list and recent activity
- Personalised, rule-based insights (overspending, unusual expenses, goals almost reached)
- Next-month expense forecast

### Transactions
- Income and expense entries with category, account, date and note
- Month-by-month navigation, all-time view, search and type filters
- Inline create / edit form with validation
- Edit and delete existing entries
- Live month summary with net amount

### Budgets
- Monthly limit per expense category
- Progress bars with over-budget detection
- Totals for budgeted, spent and remaining amounts
- Month navigation and inline editor

### Savings goals
- Target amount, amount saved, deadline and emoji icon
- Progress tracking and completion state
- Overall saved / target summary
- Inline editor, edit and delete

### Reports & insights
- Six-month income vs expense comparison
- Category breakdown with shares
- Financial health score out of 100
  - Savings rate (25 pts)
  - Budget control (25 pts)
  - Goal progress (25 pts)
  - Emergency buffer (25 pts)
- Explanations of how the score is built
- Generated insights, including a simple anomaly check

### Settings
- Database location and size
- Open the data folder
- Reset the demo database
- Privacy and usage notes

---

## Architecture

The solution follows a clean layering:

```
MindMoney.Core            Domain models + pure financial analytics + repository contract
        ▲
MindMoney.Infrastructure  EF Core SQLite context, demo seeding, repository implementation, DI
        ▲
MindMoney.Application     MVVM view models, view items, formatting, input parsing, service contracts
        ▲
MindMoney.Desktop         WPF application: shell, views, theme, converters, dialog service

MindMoney.Tests           xUnit tests for analytics, parsing, seeding and data integrity
```

| Project | Responsibility |
| --- | --- |
| `src/MindMoney.Core` | Entities (`Account`, `Category`, `Transaction`, `Budget`, `SavingsGoal`), analytics (`FinancialAnalytics`) and `IFinanceRepository` |
| `src/MindMoney.Infrastructure` | `FinanceDbContext`, `DbInitializer` (schema + six-month demo data), `FinanceRepository`, DI registration |
| `src/MindMoney.Application` | `MainViewModel` plus one view model per page, display records and shared formatting |
| `src/MindMoney.Desktop` | WPF shell, six views, dark emerald theme, controls, converters and app startup |
| `tests/MindMoney.Tests` | 42 unit / integration tests |

### Design principles

- **MVVM** with `CommunityToolkit.Mvvm` source generators (`[ObservableProperty]`, `[RelayCommand]`).
- **UI-free analytics** — all calculations are deterministic, pure and unit-tested.
- **Local-first** — data lives in a single SQLite file at `%LOCALAPPDATA%\MindMoney\mindmoney.db`.
- **No heavy dependencies** — charts are rendered with WPF primitives; no charting or icon packs are required.
- **Inline editing** — create and edit forms open in place instead of separate dialogs.
- **Automatic setup** — `EnsureCreated` builds the schema and seeds realistic demo data on first launch (no migrations needed for this scope).

---

## Tech stack

- .NET 10 (`net10.0`, WPF on `net10.0-windows`)
- WPF with a custom dark theme
- Entity Framework Core 10 + SQLite
- CommunityToolkit.Mvvm 8.4
- Microsoft.Extensions.DependencyInjection 10
- xUnit 2.9 + Microsoft.NET.Test.Sdk

---

## Getting started

### Requirements

- Windows 10/11
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (the repository pins SDK `10.0.402` in `global.json`)

### Build and run

```powershell
dotnet restore MindMoney.sln
dotnet build MindMoney.sln
dotnet run --project src/MindMoney.Desktop
```

Or open `MindMoney.sln` in Visual Studio 2022+ and start `MindMoney.Desktop`.

### Tests

```powershell
dotnet test MindMoney.sln
```

The test suite covers:

- monthly summaries, trends, category breakdowns and budget usage
- balance calculation and weighted expense forecast
- financial health scoring and insight generation
- locale-independent amount parsing and date parsing
- database creation, seeding and idempotency

---

## Demo data

On first launch the app seeds **six months** of realistic Moroccan-dirham data:

- 3 accounts: Main Bank, Cash and Savings
- 12 categories (2 income, 10 expense)
- Around 80 transactions spread across the last six months
- Monthly budgets for 8 expense categories (last 3 months)
- 3 savings goals: Emergency Fund, Summer Trip and Home Office

Dates are generated relative to the current day, and entries in the future are skipped. The seed is deterministic, so charts are stable between runs.

You can rebuild the demo dataset at any time from **Settings → Reset demo data**.

---

## Data location

```
%LOCALAPPDATA%\MindMoney\mindmoney.db
```

The folder also contains `mindmoney.db-wal` / `-shm` files while the app is running (SQLite WAL mode) and a `crash.log` file if an unexpected error occurs.

Deleting the database file is safe: it will be recreated and seeded on the next launch.

---

## Input tips

- Amounts accept `1500`, `1 500,50`, `1500.50` and `1.500,50`.
- Dates accept `2026-12-12`, `12/12/2026`, `01/02/2026` and `31-01-2026`.
- The currency is displayed as `DH`.

---

## Repository layout

```
MindMoney.sln
Directory.Build.props          Shared compiler settings
global.json                    SDK pin (10.0.402)
src/
  MindMoney.Core/
    Analytics/                 FinancialAnalytics + result records
    Contracts/                 IFinanceRepository
    Models/                    Entities and enums
  MindMoney.Infrastructure/
    Data/                      FinanceDbContext, DbInitializer
    Repositories/              FinanceRepository
    DependencyInjection.cs
  MindMoney.Application/
    Common/                    PageViewModel base
    Services/                  IDialogService, IAppInfo
    ViewModels/                Main, Dashboard, Transactions, Budgets, Goals, Reports, Settings
    InputParsing.cs
    MoneyFormat.cs
    ViewItems.cs
  MindMoney.Desktop/
    Controls/                  KpiCard
    Converters/
    Resources/Theme/           Colors, typography, control styles
    Services/                  Dialog service, app environment
    Views/                     Six page views
    App.xaml / MainWindow.xaml
tests/
  MindMoney.Tests/
```

---

## Notes

- The application targets .NET 10 and was developed and verified with SDK `10.0.402`.
- No migrations are used: the schema is created with `EnsureCreated` and demo data is seeded only when the database is empty.
- Windows is required for the WPF desktop project; the other projects and tests are platform-neutral.
