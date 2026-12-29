# MinimDev Clean Architecture Scaffolder

![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)
![MAUI Blazor](https://img.shields.io/badge/MAUI_Blazor-Hybrid-512BD4?logo=blazor)
![Clean Architecture](https://img.shields.io/badge/Architecture-Clean-brightgreen)
![CQRS](https://img.shields.io/badge/Pattern-CQRS-blue)

**MinimDev Clean Architecture Scaffolder (ArchStudio)** is a desktop-based GUI tool built with .NET 10 MAUI Blazor Hybrid. It automatically creates new modular solutions and generates full-stack enterprise boilerplate compatible with **[`Minimdev.CleanArchitecture.Template` v1.11.0+](https://www.nuget.org/packages/Minimdev.CleanArchitecture.Template)** — adhering to **Clean Architecture**, **CQRS**, **compile-time Source-Generated `Mediator` (MIT)**, **PBAC security**, and **MudBlazor WebUI**.

This tool scaffolds Domain Entities, CQRS Commands/Queries, FluentValidation validators, Repositories, EF Core Configurations, REST API Controllers, PBAC Permissions, and MudBlazor CRUD Pages/Dialogs in seconds.

## 🚀 Features

- **✨ New Solution Wizard (`v1.11.0+`):** Create brand-new Clean Architecture solutions right from the sidebar — choose **SQL Server**, **PostgreSQL**, or **SQLite**, toggle optional modules (**Blazor WebUI**, **Sample Product**, **MassTransit Messaging**, **Hangfire Jobs**, **OpenTelemetry**, **Docker**, **Tests**), preview the exact `dotnet new cleanarch` CLI command, and open the new workspace in one click.
- **Modular Workspace Awareness:** Automatically detects API-only (`--use-webui false`) and blank-slate (`--include-sample false`) solutions, disabling frontend generation when `WebUI` is absent so no phantom folders or errors occur.
- **Visual Entity Builder:** Define entities, relationships, and properties via an interactive desktop UI (or import existing C# entities).
- **Strict v1.10.0 CQRS Data Access Compliance:**
  - **Commands (`Create`, `Update`, `Delete`):** Mutate exclusively via `IUnitOfWork` and `IRepository<T>`, catching only `DomainException` while letting unhandled errors flow to `ExceptionHandlingMiddleware` (`traceId`).
  - **Queries (`GetById`, `GetAll`):** Read via read-only `IApplicationDbContext` with `AsNoTracking()` and Mapster DTO projections (passes `DataAccessConventionTests` out of the box).
- **End-to-End Wiring via Roslyn:**
  - Injects `DbSet<T>` into `IApplicationDbContext` and `ApplicationDbContext` (+ global soft-delete query filters).
  - Auto-registers custom `I{Entity}Repository` implementations in `Persistence/DependencyInjection.cs`.
  - Injects granular PBAC constants (`Permissions.{Entity}.*`) into both `Application` and `WebUI`, registers typed HTTP clients, and adds MudBlazor navigation links.
- **Full MudBlazor Frontend Generation:** Generates list pages, create/edit/detail dialogs, and typed API client services.
- **Customizable Scriban Templates:** All `.sbn` templates under `Templates/` can be tailored to your team's conventions.

## 🛠️ Technologies Used

- **UI Framework:** .NET 10 MAUI Blazor Hybrid (Windows `win-x64` unpackaged desktop)
- **Template Engine:** Scriban
- **Syntax Parsing & Code Injection:** Roslyn (`Microsoft.CodeAnalysis.CSharp`)
- **Target Architecture:** Clean Architecture v1.10.0, CQRS, Source-Generated `Mediator`, EF Core 10, PBAC, MudBlazor

## ⚠️ Prerequisites

Since ArchStudio is built as a Desktop App using .NET MAUI Blazor Hybrid, you **must** have the .NET MAUI workload installed on your machine to build and run the source code.

Run the following command to install the required MAUI workloads:
```bash
dotnet workload install maui
```

## 📦 Getting Started

1. **Clone the repository:**
   ```bash
   git clone https://github.com/MinimDev/minimdev-clean-architecture-scaffolder.git
   ```
2. **Build the project:**
   Open the folder in your terminal and run:
   ```bash
   dotnet build
   ```
3. **Run ArchStudio:**
   ```bash
   dotnet run
   ```
4. Define your entity, configure scaffolding options, and hit **Run Scaffold**!

## 📖 Documentation

For detailed instructions on how to use the scaffolding engine, manage entities, and customize the output, please refer to the [User Guide](User_Guide.md).

## 🤝 Contributing

Contributions, issues, and feature requests are welcome! Feel free to check the issues page.

## 📝 License

This project is open-source and available under the MIT License.
