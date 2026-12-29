# MinimDev ArchStudio User Guide

Welcome to the **MinimDev Clean Architecture Scaffolder (ArchStudio)** user guide. This guide will walk you through the process of generating a fully functional CRUD API endpoint utilizing Clean Architecture principles.

## 📌 1. Target Project Setup (or Create New Solution)
Before generating code, ArchStudio needs to know where to output the files:

- **Create a New Modular Solution (`v1.11.0+`):** Click **✨ New Solution** in the top-left sidebar to launch the interactive solution wizard. Choose your **Database Provider** (`SQL Server`, `PostgreSQL`, or `SQLite`), toggle optional modules (`Blazor WebUI`, `Sample Product CRUD`, `MassTransit`, `Hangfire`, `OpenTelemetry`, `Docker`, `Tests`), and click **Create & Open Workspace**.
- **Open an Existing Solution:** Click the **Workspace** card in the sidebar to browse to an existing Clean Architecture solution folder.

By default, ArchStudio works with both full-stack and API-only (`--use-webui false`) Clean Architecture solutions containing:
- `Domain` layer
- `Application` layer
- `Infrastructure.Persistence` layer
- `WebAPI` layer (and optional `WebUI` layer)

Make sure the path to your target `.NET` solution is accessible.

## 📌 2. Defining the Entity
1. Open the ArchStudio desktop application.
2. In the sidebar, select the **Entity Builder**.
3. **Entity Name:** Enter the singular name of your entity (e.g., `Supplier`, `Product`, `Customer`). The engine will automatically determine the plural form.
4. **Properties:** Add properties for your entity.
   - You **do not** need to manually add auditing fields (like `IsDeleted`, `CreatedAt`, etc.). If your entity inherits from `BaseAuditableEntity` or `ISoftDeletable`, the framework handles these fields automatically.
   - Any auditable field you add will be smartly filtered out of API Data Transfer Objects (DTOs) and CQRS Commands to keep your OpenAPI / Scalar documentation clean!

## 📌 3. Scaffolding Options
Before hitting "Run Scaffold", you can fine-tune exactly what the engine generates using the checkboxes:

- **Entity class:** Generates the Domain Entity file (`Domain/Entities/Entity.cs`).
- **Domain errors:** Generates standard domain exceptions/errors.
- **Repository interface:** Generates `IEntityRepository.cs` in the Application layer.
- **CQRS - Create command:** Generates `CreateCommand`, `CreateCommandHandler` (using `IUnitOfWork`), and FluentValidation rules.
- **CQRS - Update command:** Generates `UpdateCommand`, `UpdateCommandHandler` (using `IUnitOfWork`), and FluentValidation rules. **Note:** The `UpdateCommand` binds cleanly to DTOs in the controller to avoid leaking the `Id` property into the JSON body!
- **CQRS - Delete command:** Generates `DeleteCommand` and `DeleteCommandHandler` (supports Soft Delete if your entity implements `ISoftDeletable`).
- **CQRS - Get by id query:** Generates a read-only query (`IApplicationDbContext` + `AsNoTracking()`) to fetch a single record.
- **CQRS - Get all query:** Generates a read-only paginated query (`IApplicationDbContext` + `AsNoTracking()`) to list records.
- **EF Core config:** Generates `IEntityTypeConfiguration` for the entity in the Persistence layer.
- **Repository class:** Generates the concrete repository implementation and auto-registers `IEntityRepository` in `Persistence/DependencyInjection.cs`.
- **REST controller:** Generates an `[ApiController]` with PBAC permissions (`[HasPermission]`) pointing to Source-Generated `Mediator` (`ISender`) commands/queries.

**Crucial Option: "Overwrite existing files"**
Check this box if you are regenerating an entity (for example, if you added a new property to `Supplier`). If unchecked, existing files will be skipped.

## 📌 4. Running the Scaffolder
Once your entity is defined and options are checked:
1. Click the **Run Scaffold** button.
2. The engine will instantly render the code using Scriban templates and write them to your target project directory.
3. If the **"Auto-inject DbSet in DbContext"** option is enabled, ArchStudio will safely wire `DbSet<Entity>` into `IApplicationDbContext.cs` & `ApplicationDbContext.cs`, add the repository property to `IUnitOfWork.cs` & `UnitOfWork.cs`, register `IEntityRepository` in `Persistence/DependencyInjection.cs`, and register entity PBAC permissions!

## 📌 5. Customizing Templates
ArchStudio is powered by **Scriban** templates. You have complete control over the generated code!

- Navigate to the `Templates/` folder in the ArchStudio source code.
- You can freely edit any `.sbn` file (e.g., `Templates/Application/CreateCommandHandler.sbn`).
- ArchStudio will immediately use your modified templates the next time you run a scaffold.

Happy coding and enjoy skipping hours of boilerplate work!
