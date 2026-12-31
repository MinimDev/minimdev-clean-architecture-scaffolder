# MinimDev Clean Architecture Scaffolder (ArchStudio)

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&style=flat-square)
![MAUI Blazor](https://img.shields.io/badge/MAUI_Blazor-Hybrid_(win--x64)-512BD4?logo=blazor&style=flat-square)
![Clean Architecture](https://img.shields.io/badge/Architecture-Clean_v1.11+-22c55e?style=flat-square)
![CQRS](https://img.shields.io/badge/CQRS-Source--Gen_Mediator_(MIT)-f97316?style=flat-square)
![License: MIT](https://img.shields.io/badge/License-MIT-22c55e?style=flat-square)

**MinimDev Clean Architecture Scaffolder (ArchStudio)** is a Windows desktop GUI built with **.NET 10 MAUI Blazor Hybrid**. It creates new modular solutions and scaffolds full-stack enterprise boilerplate tailored for **[`Minimdev.CleanArchitecture.Template` v1.11+](https://www.nuget.org/packages/Minimdev.CleanArchitecture.Template)** — following **Clean Architecture**, **strict CQRS read/write separation**, **compile-time Source-Generated `Mediator` (MIT)**, **PBAC security**, and **MudBlazor WebUI**.

---

## ✨ Key Features

### 1. New Solution Wizard (`v1.11+` Template Integration)
- Click **✨ New Solution** in the sidebar to scaffold a brand-new Clean Architecture solution without memorizing CLI flags.
- Choose your **Database Provider**: **SQL Server**, **PostgreSQL**, or **SQLite**.
- Toggle optional modules: **Blazor + MudBlazor WebUI**, **Sample Product CRUD**, **MassTransit Messaging**, **Hangfire Background Jobs**, **OpenTelemetry OTLP**, **Docker & Compose**, and **Unit & Integration Tests**.
- Shows a live **`dotnet new cleanarch`** CLI command preview and opens the created workspace in one click.

### 2. Visual Entity Builder & Smart Pluralizer
- Define entities, properties, nullability, PK/FK, navigation relationships (`1:N`, `N:1`, `1:1`, `N:M`), constraints (`MaxLength`, `Precision`, `Scale`), and MudBlazor UI icons visually.
- Auto-imports existing C# entity classes from your workspace's `Domain/Entities` folder.
- **Smart Pluralizer + Override:** Accurate English pluralization (`Box` → `Boxes`, `Branch` → `Branches`, `Key` → `Keys`, `Category` → `Categories`, `Person` → `People`) with an optional **Plural Name** override field.
- Quick presets for **Master Fields** (`Code`, `Name`, `Description`, `IsActive`) and **Audit Fields** (`CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy`).

### 3. Dry-Run Preview Modal (Inspect Before Writing)
- Clicking **Run Scaffold** opens an interactive **2-column Preview Modal** *before* modifying any file on disk.
- Color-coded status badges for every artifact: **`CREATE`**, **`OVERWRITE`**, **`SKIP`**, and **`INJECT`** (for Roslyn/file edits).
- For **`OVERWRITE`** items, toggle between **Generated** and **Existing** code side by side, with a one-click **Copy** button.
- Files are written only after clicking **✅ Confirm & Write Files**.

### 4. EF Core Database Migration Helper (Multi-`DbContext` GUI)
- Open **🗄️ Migrations** from the top header once a workspace is loaded.
- Manages both **`ApplicationDbContext`** (`Infrastructure.Persistence`) and **`IdentityDbContext`** (`Infrastructure.Identity`).
- Auto-detects `dotnet-ef` availability and existing migration files (suggests `InitApplicationDbContext` / `InitIdentity` when a `Migrations/` folder is empty).
- Run **Add Migration**, **Update Database**, or **Update Both Databases** with live stdout/stderr output streaming and a copyable CLI command preview.

### 5. JSON Schema Export / Import (`.archstudio.json`)
- Save and share your entity designs across teams with **📤 Export JSON** and **📥 Import JSON** in the sidebar.
- Uses clean, Git-diff-friendly plain UTF-8 JSON (`schemaVersion: 1`) via native Windows Open/Save file dialogs.

### 6. Modular Workspace Awareness & Unit Test Scaffolding
- Automatically detects **API-only** (`--use-webui false`) and **no-tests** (`--include-tests false`) solutions and disables unavailable layers cleanly.
- Generates **Domain Unit Tests** (`{Entity}Tests.cs`) and **FluentValidation Tests** (`Create{Entity}CommandValidatorTests.cs`) automatically when a `tests/` folder is present.

### 7. Strict `v1.10+` CQRS & Roslyn Auto-Wiring
- **Commands (`Create`, `Update`, `Delete`):** Mutate strictly through `IUnitOfWork` and `IRepository<T>`, catching only `DomainException` so unexpected errors flow to `ExceptionHandlingMiddleware` (`traceId`).
- **Queries (`GetAll`, `GetById`):** Read via read-only `IApplicationDbContext` with `.AsNoTracking()` and Mapster projections (passes `DataAccessConventionTests` out of the box).
- **Automatic Roslyn / File Wiring:**
  - Inserts `DbSet<T>` into `IApplicationDbContext` and `ApplicationDbContext` (+ soft-delete global query filter).
  - Registers custom `I{Entity}Repository` in `Persistence/DependencyInjection.cs`.
  - Injects PBAC permission constants (`Permissions.{Plural}.*`) into both `Application` and `WebUI`.
  - Registers typed WebUI API clients in `WebUI/Program.cs` and adds MudBlazor links in `NavMenu.razor` (when WebUI is present).

---

## 📋 Generated Artifacts (30 Scriban `.sbn` Templates)

| Layer | Templates (`Templates/`) | Output Path (in Target Solution) |
| :--- | :--- | :--- |
| **Domain** | `Entity.sbn`, `DomainErrors.sbn`, `IRepository.sbn` | `src/Core/{ns}.Domain/` & `Application/Common/Interfaces/` |
| **Application (CQRS)** | `Create/Update/Delete` (Command, Validator, Handler), `GetAll/GetById` (Query, Handler), `MappingConfig.sbn` | `src/Core/{ns}.Application/Features/{Plural}/` |
| **Persistence** | `EfConfiguration.sbn`, `Repository.sbn` | `src/Infrastructure/{ns}.Infrastructure.Persistence/` |
| **WebAPI** | `Controller.sbn` (API versioning, rate limiting, PBAC `[HasPermission]`) | `src/Presentation/{ns}.WebAPI/Controllers/` |
| **WebUI (MudBlazor)** | `ClientService.sbn`, `Dto.sbn`, `CreateCommandModel.sbn`, `UpdateDtoModel.sbn`, `PageList.sbn`, `Create/Edit/DetailDialog.sbn` | `src/Presentation/{ns}.WebUI/` |
| **Unit Tests** | `DomainEntityTests.sbn`, `CreateCommandValidatorTests.sbn` | `tests/{ns}.Domain.UnitTests/` & `tests/{ns}.Application.UnitTests/` |

---

## 📁 Project Structure

```text
minimdev-clean-architecture-scaffolder/
├── Components/
│   ├── Layout/
│   │   └── MainLayout.razor               # App shell, header toolbar (Migrations, Theme toggle)
│   └── UI/
│       ├── Sidebar.razor                  # Workspace picker, New Solution, Import/Export JSON, entity list
│       ├── EntityBuilder.razor            # Visual entity, plural override, property & relationship editor
│       ├── LayerSelector.razor            # Layer presets, accordions, scaffold trigger & terminal log
│       ├── NewSolutionModal.razor         # Interactive `dotnet new cleanarch` v1.11+ wizard
│       ├── PreviewScaffoldModal.razor     # Dry-run code preview & Generated vs Existing viewer
│       └── MigrationHelperModal.razor     # EF Core Add-Migration & Update-Database GUI
├── Models/
│   ├── EntityModel.cs                     # Entity schema + Pluralizer / override logic
│   ├── PropertyModel.cs                   # Property types, constraints & relationship metadata
│   └── ScaffoldOptions.cs                 # Per-layer generation flags
├── Services/
│   ├── AppState.cs                        # Workspace state & WebUI / tests detection
│   ├── CodeGenerator.cs                   # Dry-run preview engine, Scriban orchestration & Roslyn wiring
│   ├── EfMigrationService.cs              # Safe `dotnet ef` runner with real-time log streaming
│   ├── EntityParserService.cs             # Existing C# entity parser
│   ├── FileManager.cs                     # Workspace detection & file I/O
│   ├── Pluralizer.cs                      # Smart English pluralizer
│   ├── SchemaStorageService.cs            # `.archstudio.json` serializer / deserializer
│   ├── TemplateEngine.cs                  # Scriban renderer
│   ├── WindowsFilePicker.cs               # WinRT Open/Save JSON dialogs
│   └── WindowsFolderPicker.cs             # WinRT FolderPicker dialog
├── Templates/                             # 30 customizable Scriban `.sbn` templates
├── docs/planning/                         # Implementation plans & execution history
├── README.md
└── User_Guide.md
```

---

## 🛠️ Technologies Used

- **UI Framework:** .NET 10 MAUI Blazor Hybrid (Windows `win-x64` unpackaged desktop, `WindowsAppSDKSelfContained`)
- **Template Engine:** Scriban
- **Code Analysis & Injection:** Roslyn (`Microsoft.CodeAnalysis.CSharp`)
- **Target Architecture:** `Minimdev.CleanArchitecture.Template` v1.11+ (EF Core 10, Source-Generated `Mediator`, PBAC, MudBlazor)

---

## ⚠️ Prerequisites

- **Windows 10/11 (x64)** with **.NET 10 SDK**
- **.NET MAUI workload:**
  ```powershell
  dotnet workload install maui
  ```
- **Target Template (for New Solution Wizard):**
  ```powershell
  dotnet new install Minimdev.CleanArchitecture.Template
  ```
- **EF Core CLI tool (for Migration Helper GUI):**
  ```powershell
  dotnet tool install --global dotnet-ef
  ```

---

## 📦 Installation, Update & Uninstall

### Option 1 — Windows Desktop Installer (Recommended — Auto-Update)
1. Download **`MinimDevArchStudio-win-Setup.exe`** from [GitHub Releases](https://github.com/MinimDev/minimdev-clean-architecture-scaffolder/releases/latest).
2. Run the installer (installs per-user to `%LocalAppData%\MinimDevArchStudio`, no Administrator privileges required, adds Start Menu shortcut).
3. **Update:** Click **🔄 Updates** in the top header inside ArchStudio to download & apply delta updates automatically.
4. **Uninstall:** Remove **MinimDevArchStudio** via Windows **Settings → Apps → Installed apps**.

### Option 2 — `.NET Global Tool` via NuGet.org (`archstudio`)
```powershell
# Install launcher tool from NuGet
dotnet tool install -g Minimdev.ArchStudio

# Launch ArchStudio (auto-downloads Windows installer on first run if not installed yet)
archstudio

# Update tool & desktop app
dotnet tool update -g Minimdev.ArchStudio
archstudio --update

# Uninstall desktop app & tool
archstudio --uninstall
dotnet tool uninstall -g Minimdev.ArchStudio
```

### Option 3 — Build & Run from Source

1. **Clone the repository:**
   ```bash
   git clone https://github.com/MinimDev/minimdev-clean-architecture-scaffolder.git
   cd minimdev-clean-architecture-scaffolder
   ```
2. **Build the project:**
   ```powershell
   dotnet build
   ```
3. **Run ArchStudio:**
   ```powershell
   dotnet run
   ```
4. **Typical Workflow:**
   1. Click **✨ New Solution** (or open an existing solution folder via **Workspace**).
   2. Define entities in **Entity Builder** (or import a shared `.archstudio.json` schema).
   3. Choose layers/presets on the right panel and click **⚡ Run Scaffold**.
   4. Review every generated file and Roslyn injection in the **Dry-Run Preview Modal**, then click **✅ Confirm & Write Files**.
   5. Open **🗄️ Migrations** from the header to run `Add Migration` (`InitApplicationDbContext` / `InitIdentity`) and `Update Both Databases`.

---

## 📖 Documentation

- **[User Guide](User_Guide.md)** — Step-by-step usage, entity configuration, EF Core migrations, and template customization.
- **[Implementation Plan — Enhancements](docs/planning/IMPLEMENTATION_PLAN_ENHANCEMENTS.md)** — Architecture notes and commit history for the Preview Modal, Migration Helper, Pluralizer, Unit Tests, JSON Schema, and UI cleanup.

---

## 🤝 Contributing

Contributions, issues, and feature requests are welcome!

## 📝 License

This project is open-source and available under the **MIT License**.
