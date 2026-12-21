<p align="left">
  <img src="SLib.DesktopApp/Assets/SLib.png" alt="SLib Icon" width="72" />
</p>

# SLib — Integrated Library Management System (WinForms + SQL Server)

A modern, minimalist **Windows Forms (.NET 10) + SQL Server** desktop application designed around real-world library circulation workflows, transactional data integrity, and bilingual support (**Vietnamese / English**).

---

## Key Features

### 1. Real-World Circulation Desk (`LoanDeskView` & `ReturnDeskView`)
- **Dual Checkout Flow**:
  - *Instant Barcode Scan*: Scan or enter a book copy barcode (`Enter`) to validate status (`Available`, non-`Damaged`, active title) and add directly to a multi-book checkout cart.
  - *Catalog Search & Shelf Guidance*: Look up by title, author, or ISBN to see live stock (`Available / Total`), exact physical shelf guidance (**Floor · Room · Shelf**), and earliest expected return date (`MIN(DueAt)`) when out of stock.
- **Timed Pickup Hold Queue (`dbo.LoanHolds`)**:
  - Park a reader's requested copies as `Reserved` for **15 / 30 / 60 minutes** while they walk to the shelves, immediately freeing the desk for the next reader in line.
  - **Auto-expiration** releases abandoned holds back to `Available`.
  - **Smart Copy Swap**: If a reader returns to the desk holding a different physical copy of the same title, scanning it at approval automatically releases the old reservation and checks out the copy in hand inside a single `Serializable` transaction.
- **FIFO Waitlist & Smart Return Matching**:
  - Register readers on a waitlist when a title is temporarily out of stock; when any copy is returned in good condition, the system automatically holds it at the desk for 48 hours and alerts staff with the waiting reader's name and phone number.
- **Renewals & Fine Enforcement (`dbo.Fines`)**:
  - Enforces exact `RenewalCount < MaxRenewals`, blocks renewals when waitlisted/overdue/fined, and suggests overdue (`VND/day`), damaged (`50%` price), or lost (`100%` price) fines automatically on return/loss.
  - Blocks new loans, holds, and card closure (`Closed`) while a member has active loans, holds, or unpaid fines.

### 2. Catalog, Inventory & Batch Receiving (`BookReceivingView` & `DatabaseView`)
- **Title vs. Physical Copy Architecture**: Separates bibliographic titles (`Books`) from barcoded physical copies (`BookCopies`) with individual shelf locations (`Locations`), acquisition dates, prices, and conditions.
- **Batch Receiving from Excel**: Paste 2 columns (`Title / Book ID / ISBN | Quantity`), attach default shelf location (`+ Quick Add Shelf`) and acquisition price, validate all rows upfront, and generate barcoded copies atomically.
- **Bulk Operations**: Multi-select (`Ctrl` / `Shift` / `Ctrl+A`) for bulk activation/deactivation (`SetActive`) and bulk shelf reassignment (`BulkAssignLocation`).
- **Safety Constraints**: Locks `OnLoan`/`Reserved` copies from editing/deletion, blocks marking `Damaged` copies as `Available`, prevents cyclic parent–child categories via recursive CTE, and auto-stamps `Books.UpdatedAt`.

### 3. Dashboard, Settings & Bilingual UI (`StatisticsView` & `SettingsView`)
- **Real-Time KPI Dashboard**: Live counts for Titles, Copies, Available, Members, On Loan, On Hold, Overdue, Unpaid Fines, and Returned, plus an overdue follow-up list.
- **Contextual Minimalist WinForms UI**: Clean Blue & White design system (`ModernTheme`) where row actions (`Edit`, `Delete`, `Collect Payment`, `Approve Hold`, `Return Book`) appear only when valid rows are selected.
- **Live Language Switch & Policy Settings**: Switch instantly between **Tiếng Việt** and **English**, customize library title, startup screen, default hold duration, and fine rates (persisted in `%LocalAppData%\SLib\settings.json`).
- **Secure SQL Connection**: Connection string encrypted per Windows user via **DPAPI (`ProtectedData`)**; reader authentication uses **PBKDF2-SHA256** (100,000 iterations, 16-byte random salt, constant-time verification).

---

## Tech Stack
- **Frontend**: C# · .NET 10 · Windows Forms (`ModernTheme` Blue & White design system)
- **Database**: Microsoft SQL Server (`Microsoft.Data.SqlClient`, `Serializable` transactions, `UPDLOCK/HOLDLOCK`, filtered unique indexes)
- **Documentation**: Full UI wireframes, ERD, state/sequence diagrams & business rules in [Docs/DacTa_GiaoDien_Va_NghiepVu_SLib.md](Docs/DacTa_GiaoDien_Va_NghiepVu_SLib.md)

---

## Download & Run (No Coding / No Visual Studio Needed)

1. Go to the **Releases** section of this repository and download **`SLib-Portable-win-x64.zip`** *(self-contained — .NET 10 runtime is already bundled)*.
2. Extract the `.zip` folder and double-click **`SLib.DesktopApp.exe`**.
3. **Automatic First-Time Setup**:
   - If your PC already has `SQL LocalDB` or `SQL Server Express`, SLib **automatically creates `LibraryManagementDB` and loads sample books/shelves/members** with zero configuration.
   - If your PC does not have SQL Server yet, SLib displays a 2-step screen with a direct button to install **Microsoft SQL LocalDB** (*Next → Next → Finish*) and an **Auto-Setup Now** button.

---

## Building From Source (For Developers)

1. **Build & Run**:
   - Open `SLib23T1020578.slnx` in Visual Studio (.NET 10 Desktop Workload), set `SLib.DesktopApp` as Startup Project, and press **F5** — or build via CLI:
     ```bash
     dotnet build SLib23T1020578.slnx -c Release
     ```
2. **Build Portable Release Package**:
   ```powershell
   .\Publish_Portable.ps1
   ```
   Generates `publish/SLib-Portable-win-x64.zip` ready to attach to a GitHub Release.
3. **Switch Language & Customize Policy**:
   - Click **Settings** at the bottom of the left navigation bar to switch live between **Tiếng Việt** and **English**, choose your startup screen, and configure overdue/damaged/lost fine rates or hold durations.
4. **Automated SQL Verification**:
   - Set `SLIB_TEST_PASSWORD` locally and run `SqlVerification` to validate schema, transactions, bulk rollback, and reader data isolation on a temporary database.
