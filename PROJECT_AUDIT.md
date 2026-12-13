# MINDMONEY — PROJECT AUDIT

> Audit date: 2026-12-13  
> Audited solution: `MindMoney.sln` (current .NET 10 / WPF / EF Core / SQLite implementation)  
> Audit scope: every source project, XAML view, view model, repository, database path, calculation, package and executable workflow.  
> This document is the baseline for the reconstruction. No production data was modified during the audit.

---

## 1. Executive summary

The current solution is a clean, working four-layer .NET 10 WPF application with a functional
personal-finance core: transactions, budgets, savings goals, a dashboard, reports, settings, a
local SQLite database and 42 passing tests. It is a solid foundation, but it is **not yet the
product described in the target brief**.

The largest gaps are structural, not cosmetic:

1. **No authentication or data ownership.** All financial tables are global. Any local profile
   sees the same data, and there is no login, registration, password hashing, logout or
   per-user isolation.
2. **Single dark theme only.** All colors are hardcoded into one `Colors.xaml`, with many
   hardcoded hex values inside views. There is no light theme, no theme switching and no
   persisted preference.
3. **Legacy dashboard composition.** It is a competent dark dashboard, but it uses repeated
   rectangular cards and custom bar sketches. The brief requires a completely new premium
   light-first fintech identity, asymmetric layouts, 3D-inspired artwork and LiveCharts2.
4. **Several required product areas do not exist:** accounts management, goal contributions,
   rule-based categorization, explainable anomaly detection, multi-horizon forecasting,
   what-if simulator, financial assistant, report export, database backup and safe schema
   migrations.
5. **No charting library.** Charts are primitive custom WPF bars. LiveCharts2 must be
   introduced and used for real charts.
6. **Schema evolution is destructive.** `EnsureCreated` is used and the only reset path deletes
   the complete database. There is no safe upgrade or backup procedure.
7. **Financial health score is arbitrary and opaque.** It is capped at 25+25+25+25 with a
   neutral budget component and does not consider expense ratio, stability or consistency.
8. **Goal progress is a hand-edited number,** not the sum of recorded contributions.

Everything below classifies the current implementation feature by feature, then defines the
target architecture, migration strategy and acceptance criteria used for the reconstruction.

---

## 2. Solution inventory

### Projects

| Project | Target | References | Responsibility |
| --- | --- | --- | --- |
| `MindMoney.Core` | `net10.0` | — | Entities, enums, analytics, repository contract |
| `MindMoney.Infrastructure` | `net10.0` | Core | EF Core context, SQLite seeding, repository, DI |
| `MindMoney.Application` | `net10.0` | Core | View models, view items, formatting, parsing, service contracts |
| `MindMoney.Desktop` | `net10.0-windows` | Application, Infrastructure | WPF shell, views, theme, converters, desktop services |
| `MindMoney.Tests` | `net10.0` | Core, Application, Infrastructure | xUnit tests (42 currently) |

### Packages currently used

- `Microsoft.EntityFrameworkCore.Sqlite` 10.0.16
- `Microsoft.Extensions.DependencyInjection` / `.Abstractions` 10.0.16
- `CommunityToolkit.Mvvm` 8.4.2
- xUnit 2.9.3 + `Microsoft.NET.Test.Sdk`
- No charting, logging, security or export libraries.

### Runtime data

- Database: `%LOCALAPPDATA%\MindMoney\mindmoney.db` (SQLite, WAL mode).
- Tables: `Accounts`, `Categories`, `Transactions`, `Budgets`, `Goals`.
- Current local database (verified 2026-12-13): 3 accounts, 12 categories,
  ~81 transactions, 25 budgets, 4 goals. It contains real user-entered data and demo data.
- There is **no schema version marker**, no migration history, no user table and no backup
  mechanism.

### Build / verification baseline

- `dotnet build MindMoney.sln`: 0 warnings, 0 errors.
- `dotnet test MindMoney.sln`: 42/42 pass.
- UI automation: all six pages navigate; transaction, budget and goal creation persist.
- Binding trace: no binding errors during the tested flows.
- WPF app starts, seeds a database, and closes cleanly.

The baseline is healthy engineering-wise, but the product scope is far behind the brief.

---

## 3. Feature classification matrix

Legend:

- **WORKING** — implemented end-to-end and verified.
- **PARTIALLY WORKING** — core path works, but important requirements or correctness cases are missing.
- **BROKEN** — unreliable, incorrect or unable to meet its stated purpose.
- **PLACEHOLDER** — interface/empty shell exists without real functionality.
- **REDESIGN REQUIRED** — works, but is explicitly rejected by the new product direction.

### 3.1 Application shell and navigation

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Main window shell | WORKING | Sidebar + header + `ContentControl`; all pages load. |
| Navigation between 6 pages | WORKING | `MainViewModel.NavigateCommand`; UI automation verified. |
| Keyboard/automation navigation | PARTIALLY WORKING | Radio buttons expose selection, but invoking automation `Select()` did not trigger commands; manual click/focus+space works. |
| Page lifecycle | WORKING | `LoadAsync` refresh on each navigation. |
| Global error display | PARTIALLY WORKING | `ErrorMessage` exists on pages but is rarely rendered; unhandled errors fall back to `MessageBox`. |
| Toast/notification system | PLACEHOLDER | No inline feedback after saves/deletes; only message boxes. |
| Logout / profile switcher | PLACEHOLDER | No users, no profile area. |
| Theme toggle in shell | PLACEHOLDER | Dark only. |

**Required:** premium shell with grouped navigation, 9 destinations (Dashboard, Transactions,
Accounts, Budgets, Goals, Simulator, Assistant, Reports, Settings), profile card, logout,
theme toggle, toast notifications and animated page transitions.

### 3.2 Authentication and security

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| User registration | PLACEHOLDER | No `User` entity, no auth service, no UI. |
| Login / logout | PLACEHOLDER | App opens directly into financial data. |
| Password hashing | PLACEHOLDER | Nothing implemented; no plaintext exists yet because there are no passwords. |
| Session handling | PLACEHOLDER | No concept of a signed-in user. |
| Per-user data isolation | BROKEN (structurally) | All tables are global; repository has no user filter. |
| Local-first privacy | WORKING | Data stays in SQLite; no network calls. |
| Validation / error handling on auth | PLACEHOLDER | No auth forms. |
| Legacy data adoption | PLACEHOLDER | Existing global data has no owner after introducing auth; no claim path. |

**Required:** register/login/logout, PBKDF2 password hashing, validation, generic login errors,
per-user repositories, first-user claim of legacy data, auth UI, session service, safe
transition between auth and main window, tests for isolation and hashing.

### 3.3 Accounts

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Account entity and multiple accounts | WORKING | `Account` with type, starting balance, color; 3 seeded accounts. |
| Account CRUD | BROKEN (missing) | Repository exposes only `GetAccountsAsync`; no create/edit/delete, no UI. |
| Account balances | WORKING | `TotalBalance = sum(starting) + signed transactions`; verified by test. |
| Per-account balance computation | PARTIALLY WORKING | Only aggregate total is computed; no per-account balance display or test. |
| Account-specific transactions | PARTIALLY WORKING | Transactions reference an account, but no account filter in Transactions UI. |
| Safe account deletion | BROKEN (missing) | No validation, no last-account guard. |
| Account type handling | PARTIALLY WORKING | Enum exists (`Cash`, `Bank`, `Savings`, `CreditCard`), displayed only in seed data. |

**Required:** accounts page, create/edit/delete with guards, per-account balances and counts,
account filter in transactions, validation that referenced accounts belong to the signed-in
user.

### 3.4 Transactions

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Create | WORKING | Verified through UI automation; persists to SQLite. |
| Edit | WORKING | Inline editor updates existing rows. |
| Delete | WORKING | Confirmation + repository delete. |
| View details | PARTIALLY WORKING | Rows show date/category/account/note/amount; no dedicated details view. |
| Search | WORKING | Case-insensitive search over category, account, note, amount. |
| Type filtering | WORKING | All / expense / income. |
| Month navigation + all-time view | WORKING | Prev/next bounded at current month. |
| Sorting | BROKEN (missing) | Always date descending; no sort control. |
| Account filtering | BROKEN (missing) | No account selector in filters. |
| Category suggestion | PLACEHOLDER | Manual category selection only. |
| Validation | WORKING | Amount/date/category/account validation; locale-independent parsing tested. |
| Immediate statistics refresh | PARTIALLY WORKING | Parent page reloads, but other cached page view models are not notified until navigated. |
| Data isolation | BROKEN (missing) | Repository returns all transactions. |

**Required:** detail panel, sorting options, account filter, rule-based category suggestion,
user-scoped queries, consistent refresh, premium table/toolbar, tests for filters/edit/delete.

### 3.5 Budgets

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Monthly category budgets | WORKING | Unique per category/month, seeded for 3 months. |
| Create/edit/delete | WORKING | Inline editor, unique upsert behavior. |
| Spending progress / remaining | WORKING | Derived from actual transactions; over-budget flag tested. |
| Month navigation | WORKING | Prev/next with current-month cap. |
| Overspending alerts | PARTIALLY WORKING | Item shows "Over by …"; no global warning / alert card. |
| Budget history | BROKEN (missing) | Only one month loaded at a time. |
| Period comparisons | BROKEN (missing) | No previous-month spending delta. |
| Copy last month's budgets | BROKEN (missing) | No carry-forward. |
| Recalculation after transaction changes | WORKING | Recomputed on page load from transactions. |
| Isolation | BROKEN (missing) | Global budgets. |

**Required:** alert overview, 6-month history, previous-month comparison per category,
copy-previous-month action, scoped data, guard unique constraints per user.

### 3.6 Savings goals

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Create/edit/delete goals | WORKING | Inline form, icon palette, deadline. |
| Target and progress | PARTIALLY WORKING | Progress is a manually edited `SavedAmount`, not a contribution ledger. |
| Contributions | BROKEN (missing) | No contribution entity, history, add/remove flow. |
| Completion state | WORKING | Derived from `SavedAmount >= TargetAmount`. |
| Deadline display | WORKING | Short date text. |
| Goal history | BROKEN (missing) | No contribution dates/history. |
| Overall summary | WORKING | Total saved / target with percentage. |
| Isolation | BROKEN (missing) | Global goals. |

**Required:** contribution ledger as the source of truth, add/remove contribution with date and
note, history UI, progress from contributions, migration of existing saved amounts, tests.

### 3.7 Dashboard

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Balance / income / expense / savings rate | WORKING | Real calculations from repository. |
| Health score summary | PARTIALLY WORKING | Score displayed but algorithm is arbitrary; components not explained in UI. |
| Six-month trend | WORKING | Custom bar sketches, not a chart library. |
| Category breakdown | WORKING | Bars with icons and amounts. |
| Budget watch | WORKING | Top 4 budgets. |
| Insights | PARTIALLY WORKING | Rule-based but limited; anomaly check is a single largest transaction vs monthly average; no data thresholds. |
| Forecast | PARTIALLY WORKING | Expense only, no confidence/insufficient-data state, excludes income, no shortfall. |
| Recent activity | WORKING | Last 7 transactions. |
| Goals on dashboard | BROKEN (missing) | No goals section on dashboard. |
| Upcoming obligations | BROKEN (missing) | Not detected. |
| Visual composition | REDESIGN REQUIRED | Repeated uniform cards, dark-only, custom bars; brief rejects this direction. |
| 3D / glass artwork | PLACEHOLDER | None. |
| LiveCharts2 | BROKEN (missing) | Library not installed; custom primitive bars used. |

**Required:** complete asymmetric dashboard redesign with hero balance + artwork, stat strip,
LiveCharts cash-flow and category charts, insight rail, goals progress, budget watch, recent
activity, forecast and upcoming obligations; all values from real data.

### 3.8 Financial analytics / calculations

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Monthly summary | WORKING | Tested including month boundary and zero data. |
| Monthly trend / padding | WORKING | Tested. |
| Category breakdown | WORKING | Tested including income mode. |
| Budget usage | WORKING | Tested over-budget ratio and remaining. |
| Total balance | WORKING | Tested starting balances + signed transactions. |
| Weighted expense forecast | PARTIALLY WORKING | 50/30/20 weighted average; ignores income, confidence and shortfall. |
| Health score | REDESIGN REQUIRED | 25/25/25/25 split, neutral 15 for missing budgets (can produce 95 with an exceeded budget), ignores expense ratio, stability and consistency. |
| Insights | PARTIALLY WORKING | Budget/savings/category/forecast/goal insight; anomaly uses a crude monthly average of total expenses; alerts can trigger with little data. |
| Rule-based categorization | BROKEN (missing) | None. |
| Anomaly detection | PARTIALLY WORKING | One heuristic only, no category-level or statistical threshold with minimum sample sizes. |
| Recurring obligations | BROKEN (missing) | None. |
| What-if simulation | BROKEN (missing) | None. |
| Assistant | BROKEN (missing) | None. |
| Decimal money use | WORKING | All monetary models use `decimal`. |
| Locale formatting | WORKING | `fr-MA` number formatting + independent parser; tested. |
| Consistent calculations across screens | PARTIALLY WORKING | Shared `FinancialAnalytics`, but each VM recomputes summaries/trends differently and health/forecast are duplicated in display logic. |

**Required:** documented 100-point health algorithm; forecast result with confidence and
shortfall; anomaly detection with minimum history; recurring obligations; rule-based
categorization; what-if simulator; assistant; one calculation pipeline consumed by all screens;
tests for boundary/realistic inputs.

### 3.9 Reports & insights

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Six-month trend view | WORKING | Custom bars, current month context. |
| Category breakdown | WORKING | Top 6. |
| Health breakdown | PARTIALLY WORKING | Four components displayed; algorithm opaque. |
| Insight list | PARTIALLY WORKING | Same limited insight set as dashboard. |
| Monthly report | PARTIALLY WORKING | Current month metrics only. |
| Annual report | BROKEN (missing) | No year selector or yearly aggregation. |
| Savings history | BROKEN (missing) | No contribution ledger. |
| Export | BROKEN (missing) | No CSV/HTML/PDF. |
| LiveCharts2 visualizations | BROKEN (missing) | Custom bars only. |
| Period comparisons | PARTIALLY WORKING | Averages only; no prior-period deltas. |
| Report consistency | PARTIALLY WORKING | Values recalculated in the VM with slight differences from dashboard. |

**Required:** monthly/annual modes, year and month selection, LiveCharts charts, category table,
savings history, readable health explanation, CSV and branded HTML export from one report
model, tests.

### 3.10 Settings & preferences

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Database path/size display | WORKING | Shown in settings. |
| Open data folder | WORKING | Explorer integration. |
| Reset demo data | WORKING but unsafe | Deletes the entire database with all users/data; no backup. |
| Theme selection | BROKEN (missing) | No theme service. |
| Profile / logout | BROKEN (missing) | No auth. |
| Backup/restore | BROKEN (missing) | None. |
| Export all data | BROKEN (missing) | None. |
| Preference persistence | BROKEN (missing) | Nothing is persisted. |
| About / privacy notes | PARTIALLY WORKING | Basic copy only. |
| Demo data seeding for a user | PARTIALLY WORKING | Global seed on first run only. |

**Required:** profile card, logout, appearance (light/dark), backup (VACUUM INTO), export, reset
demo data for the current user only, storage info, about, theme persistence, tests.

### 3.11 Visual identity and UX

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Design system | PARTIALLY WORKING | Central `Colors.xaml`, but many hardcoded hex values in views and templates. |
| Light theme | BROKEN (missing) | Dark-only palette. |
| Dark theme | PARTIALLY WORKING | Existing dark theme, but not audited/designed against target copy; many low-contrast hardcodes. |
| Theme switching | BROKEN (missing) | None. |
| Typography | PARTIALLY WORKING | Segoe UI + Consolas; limited hierarchy. |
| Premium light fintech look | REDESIGN REQUIRED | Current design is dark dashboard with uniform cards. |
| Distinctive 3D/glass elements | BROKEN (missing) | No illustrations or artwork. |
| Empty states | PARTIALLY WORKING | Text-only "no data" messages; no designed illustrations. |
| Animations | PARTIALLY WORKING | ComboBox popup fade only; no page/chart/artwork animation. |
| Responsive layout | PARTIALLY WORKING | Fixed-width sidebar; pages use fixed grids; minimum size 1080×700. |
| Accessibility | PARTIALLY WORKING | Some AutomationProperties; many icon-only buttons lack names; charts not accessible. |
| Dialog design | REDESIGN REQUIRED | Native `MessageBox` only. |
| Confirmation safety | PARTIALLY WORKING | Deletes confirm; reset is destructive. |
| Notification feedback | PLACEHOLDER | No toast/inline success. |
| Onboarding | PLACEHOLDER | No welcome/auth/welcome-back experience. |

**Required:** complete light-first design system, purpose-built dark theme, dynamic resources,
theme persistence, 3D-inspired artwork, custom dialogs, toasts, page transitions, accessible
controls, premium auth/onboarding.

### 3.12 Charts

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Cash-flow chart | PARTIALLY WORKING | Hand-built `MonthlyBar` heights, no axes, no tooltips. |
| Category chart | PARTIALLY WORKING | Progress bars, not a donut/chart. |
| Reports charts | PARTIALLY WORKING | Same custom bars. |
| Chart theming | BROKEN (missing) | Colors hardcoded in view items (`#2ED3A3`, `#FF6B85`). |
| LiveCharts2 requirement | BROKEN (missing) | Package not installed. |
| Interactive tooltips/animations | BROKEN (missing) | None. |

**Required:** add LiveCharts2 2.2.x, themed line/area, column and pie/donut charts with
tooltips, animations and accessible summaries; keep calculations in Core.

### 3.13 Database, persistence and migrations

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| SQLite persistence | WORKING | EF Core; file in LocalAppData. |
| Schema creation | WORKING | `EnsureCreatedAsync`. |
| Safe schema evolution | BROKEN | No migrations, no `user_version`, no backup. Adding auth/goal contributions would fail or require deletion. |
| Data preservation | BROKEN | `ResetAsync` deletes the database. |
| Transactional writes | PARTIALLY WORKING | EF `SaveChanges` is transactional per call; multi-step goal creation + contribution is not atomic. |
| Indexes | PARTIALLY WORKING | Date/category and unique category name/budget month; no user indexes. |
| Referential integrity | WORKING | Restrict/cascade configured. |
| Money precision | WORKING | `decimal(18,2)` mapped. |
| Concurrency | PLACEHOLDER | No concurrency token; single-user desktop so low risk, but edits can be lost across windows. |
| Backup/export | BROKEN (missing) | None. |
| Data isolation | BROKEN (missing) | No `UserId`. |

**Required:** versioned schema (`PRAGMA user_version` or EF migrations), automatic backup
before upgrade, additive SQL migration from v0, claim of legacy rows by first account,
per-user indexes/constraints, `VACUUM INTO` backup, user-only reset.

### 3.14 Services / architecture / dependencies

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Layering | WORKING | Core → Infrastructure → Application → Desktop (Desktop references both). |
| MVVM | WORKING | CommunityToolkit source generators; no financial logic in code-behind. |
| Dependency injection | WORKING | Desktop composition root; `AddInfrastructure`. |
| Async data access | WORKING | All repository calls async; VMs await. |
| Logging | PLACEHOLDER | Only `crash.log`; no `Microsoft.Extensions.Logging`. |
| Dialog service | PARTIALLY WORKING | Interface exists, implementation is native MessageBox. |
| App info service | WORKING | Database path + version. |
| Export service | BROKEN (missing) | None. |
| Theme service | BROKEN (missing) | None. |
| Settings service | BROKEN (missing) | None. |
| Session service | BROKEN (missing) | None. |
| Chart service | BROKEN (missing) | None. |
| Refresh coordination | PARTIALLY WORKING | Pages reload on navigation; no cross-page invalidation event. |
| Repository scope | PARTIALLY WORKING | Singleton factory; no user/session context. |
| Duplicated logic | PARTIALLY WORKING | Trend/height/delta/health formatting repeated in VMs. |
| Unnecessary dependencies | WORKING | Lean package set today; will add LiveCharts2 + logging. |

**Required:** add auth/session, theme, settings, export, notification, maintenance services;
structured logging; central display builders; scoped repository; async/transactional operations;
no DB queries in code-behind.

### 3.15 Tests and QA

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Core analytics tests | WORKING | 39 tests at baseline; comprehensive month/trend/category/budget/forecast/health/insight. |
| Parsing tests | WORKING | Locale independence and invalid input covered. |
| Infrastructure tests | WORKING | Seed/idempotency/reset (file DB). |
| Auth tests | BROKEN (missing) | No auth. |
| Account/contribution/export/simulator/assistant tests | BROKEN (missing) | None. |
| Migration tests | BROKEN (missing) | None. |
| UI automation | PARTIALLY WORKING | Smoke tested six pages and three create flows; no auth/theme/contribution/simulator/assistant flows. |
| Binding error checks | WORKING (one-off) | Temporary trace verified zero binding errors in the tested flow. |
| Performance tests | BROKEN (missing) | None. |

**Required:** extend tests for every new calculation/service, CRUD isolation, migrations,
export builders and assistant intents; maintain UI automation for the complete workflow
(register → login → create data → theme → restart → persistence).

### 3.16 Build and delivery

| Feature | Status | Evidence / notes |
| --- | --- | --- |
| Build | WORKING | 0 warnings/errors. |
| App icon | WORKING | Custom ICO. |
| README | PARTIALLY WORKING | Describes old features; must be rewritten. |
| Audit document | THIS FILE | — |
| TODO/roadmap | PARTIALLY WORKING | Informal only; this audit defines the staged plan. |
| Installer / publish profile | BROKEN (missing) | No self-contained publish instructions/profile. |

**Required:** updated README, audit, final publish instructions, reproducible build, tests and
smoke scripts documented.

---

## 4. Detailed architectural findings

### 4.1 Data model

Current entities are clean but single-tenant:

```
Account 1 ── * Transaction * ── 1 Category 1 ── * Budget
SavingsGoal (SavedAmount scalar)
```

Problems:

- No `User`; no `UserId` on any finance table.
- `SavingsGoal.SavedAmount` is a scalar and the UI edits it directly. It cannot represent
  contributions, dates or history.
- `Category.Name` has a global unique index — incompatible with per-user category sets.
- `Budget` uniqueness is global `(CategoryId, Month)` — must become
  `(UserId, CategoryId, Month)`.
- No indexes for user-scoped query paths.
- No recurring-obligation model required; can be derived.
- No soft deletion; deleting a goal would lose its contribution history (cascade acceptable),
  deleting an account with transactions is currently impossible but also has no UI.

### 4.2 Repository

- `IFinanceRepository` has only read methods for accounts/categories and CRUD for
  transactions/budgets/goals.
- No account CRUD, no contribution methods, no user scoping, no backup/export, no validation
  that a referenced account/category belongs to the current user.
- `ResetDemoDataAsync` explicitly calls `EnsureDeletedAsync` on the whole database — unsafe
  once accounts exist.
- A singleton repository uses a context factory; this is fine once a session service supplies
  the active user id.

### 4.3 Financial calculations

- Shared summary/trend/category/budget/balance calculations are good and tested.
- Health score has a **neutral budget bonus** and can report "Excellent" while a category is
  over budget (verified by the existing test: 95 with an exceeded budget). This must be
  replaced.
- Forecast only predicts expense, ignores income, cannot express confidence and can silently
  use the current month as fallback.
- Insight anomaly uses total monthly expense deviation vs the largest single transaction,
  which is not statistically valid.
- Display VMs duplicate calculations and formatting (trend heights, health labels, deltas).

### 4.4 UI / XAML

- 25 KB dashboard and 20 KB transactions XAML with many hardcoded colors (`#2ED3A3`,
  `#FF6B85`, `#39435A`, etc.).
- Dark-only palette in `Colors.xaml`; controls rely on dark-specific hex fallbacks.
- Repeated `Border` cards for every dashboard block.
- Custom bar chart sketches use heights produced in view items, mixing presentation math into
  the data pipeline.
- No `ScrollViewer` around the dashboard? The fixed 1280×820 target works, but smaller
  windows/min size hamper resizing.
- Native `MessageBox` does not inherit the premium identity.
- Login/onboarding, profile and theme switch do not exist.
- No designed empty states or artwork.

### 4.5 Security

- No credentials exist today, so there is no plaintext password leak — but also no security.
- Adding auth must use PBKDF2-HMAC-SHA256 with a random salt, constant-time verification and
  generic error messages.
- Future sessions remain in memory only (local desktop app); no token storage is required for
  the baseline. Theme/username preferences can be stored in JSON (non-sensitive).
- Database is protected by OS user account permissions; document this clearly.

### 4.6 Persistence / migration

- Existing database was created by `EnsureCreated` and contains user data (today: 81
  transactions, 25 budgets, 4 goals, 3 accounts).
- The new schema adds `Users`, `GoalContributions`, `UserId` columns, user-scoped indexes and
  removes scalar goal savings.
- Required safe strategy:
  1. Back up `mindmoney.db` (and WAL) before any schema change.
  2. Detect legacy schema by missing `Users`/`UserId`/version marker.
  3. Add tables and `UserId` columns with `DEFAULT 0` (orphan state).
  4. Drop/recreate affected unique indexes as user-scoped indexes.
  5. Convert each goal's `SavedAmount` into an initial `GoalContribution`.
  6. Set `PRAGMA user_version = 1`.
  7. On registration, if orphan rows exist and no user owns them, assign all orphan rows to
     the first registered user (legacy data adoption) instead of seeding demo data.
- Fresh databases are created with the new schema and `user_version = 1` directly.

---

## 5. Target architecture

### Projects (kept)

```
MindMoney.Core
  Models/User, Account, Category, Transaction, Budget, SavingsGoal, GoalContribution
  Analytics/FinancialAnalytics, Forecast, AnomalyDetection, Simulation, HealthScore
  Contracts/IFinanceRepository, IUserSession
  Security/PasswordHasher (pure)

MindMoney.Infrastructure
  Data/FinanceDbContext, DatabaseMigrator, DbInitializer (per-user seed)
  Repositories/FinanceRepository (session-scoped)
  Security/AuthenticationService, UserSession
  Services/DatabaseMaintenanceService, FileLoggerProvider
  DependencyInjection

MindMoney.Application
  ViewModels/Auth, Main, Dashboard, Transactions, Accounts, Budgets, Goals,
             Simulator, Assistant, Reports, Settings
  Services/IAuthenticationService, IThemeService, IAppSettings, IDialogService,
           IExportService, IToastService
  Intelligence/CategorySuggestionEngine, FinancialAssistant, ReportBuilder
  ViewItems, MoneyFormat, InputParsing

MindMoney.Desktop
  App, AuthWindow, MainWindow, dialogs, toast host
  Controls/LiveCharts wrappers, 3D artwork, progress rings, nav icons
  Resources/Theme/LightTheme.xaml, DarkTheme.xaml, Typography.xaml, Controls.xaml
  Services/ThemeService, SettingsService, ExportService, ToastService, DialogService
  Views/Auth, Dashboard, Transactions, Accounts, Budgets, Goals, Simulator,
        Assistant, Reports, Settings
```

### Required packages added

- `LiveChartsCore.SkiaSharpView.WPF` 2.2.0
- `Microsoft.Extensions.Logging` + `.Debug` 10.0.16
- xUnit additions stay within the existing test project.

### Non-negotiable engineering rules

- All money is `decimal`.
- All schema writes go through EF Core; multi-step operations use transactions.
- No SQL or financial calculations in code-behind or views.
- All colors come from theme dictionaries via `DynamicResource`.
- All repository queries are scoped to the signed-in user.
- All visible interactive controls have a working command and automation name.
- Predictions and anomalies state their assumptions and data sufficiency.
- No destructive migration without a backup.

---

## 6. Reconstruction roadmap (staged, build after each stage)

| Phase | Deliverable | Exit criteria |
| --- | --- | --- |
| 1 | This audit | `PROJECT_AUDIT.md` complete. |
| 2 | Data model + migration + auth backend | New schema created; legacy DB backed up/migrated; auth tests pass; existing rows claimable. |
| 3 | Repository extension + analytics/intelligence core | Account CRUD, contributions, forecast, anomaly, categorization, simulator, assistant calculations; tests pass. |
| 4 | New design system + theme service | Light/dark dictionaries, persisted preference, themed controls, charts palette. |
| 5 | Auth UI + new shell + navigation | Register/login/logout, theme toggle, toasts, 9-page nav, page transitions. |
| 6 | Core pages rebuilt | Dashboard, Transactions, Accounts, Budgets, Goals with full CRUD and real data. |
| 7 | Intelligence pages | Simulator, Assistant, Reports monthly/annual, export. |
| 8 | Settings + backup/reset/export + logging | Profile, theme, backup, safe reset, logs. |
| 9 | Themes, artwork, empty states, polish | 3D-inspired artwork, illustrations, empty states, custom dialogs, animations. |
| 10 | Testing and final build | Unit/integration tests for all new logic; UI automation for complete workflow; 0-warning build; README rewritten. |

---

## 7. Acceptance criteria summary

1. A new user can register, log in, use the app, log out, and log back in; data is isolated;
   passwords are hashed; legacy data is preserved and claimed by the first account.
2. Light is the default, dark is fully supported, switching is immediate and persists after
   restart.
3. Every page uses the new design system; no hardcoded colors; premium light fintech identity
   with custom artwork and strong hierarchy.
4. Dashboard shows real balance, income, expenses, savings rate, health, charts, insights,
   goals, budgets, recent activity, forecast and upcoming obligations.
5. Accounts, transactions, budgets and goals are fully editable and validated; goal progress
   is derived from contributions; balances/budgets update immediately.
6. Health score is documented and explainable; forecast, anomalies, categorization, simulator
   and assistant are deterministic and explainable; no fake ML.
7. Reports support monthly and annual periods and export CSV/HTML.
8. All destructive actions confirm and back up where applicable; database upgrades are safe.
9. `dotnet build` is warning-free, `dotnet test` passes, and UI automation covers the complete
   end-to-end workflow including restart persistence.
10. README, audit and TODO are current; the app is demonstration-ready.

---

## 8. Known risks and mitigations

| Risk | Mitigation |
| --- | --- |
| Migrating the existing database with user data | Backup first; additive SQL; verify counts before/after; claim orphans rather than delete; test against a copy of the current DB. |
| LiveCharts2 + dark/light theming | Use a neutral cross-theme chart palette; rebuild series on data change; keep chart hosts isolated in Desktop. |
| Huge scope in one pass | Stage by layer; build and test after each stage; never fake features. |
| Password/security mistakes | Use PBKDF2 with per-user salt, fixed-time compare, generic errors; unit tests. |
| WPF binding regressions with a complete redesign | Rebuild view-by-view; maintain binding trace checks; UI automation for each flow. |
| Legacy Visual Studio stale folders | Ignore/remove stale `tests/*.Tests/obj` directories; they are not in the solution. |

---

*End of audit. Implementation begins only after this document, guided by the phases above.*
