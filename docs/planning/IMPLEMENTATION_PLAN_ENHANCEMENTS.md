# Implementation Plan — MinimDev ArchStudio Enhancement (Items 5, 4, 1, 2)

> **Target Repo:** `minimdev-clean-architecture-scaffolder` (ArchStudio)  
> **Baseline:** Commit `d7ca92e` (`.NET 10 MAUI Blazor Hybrid`, `MauiVersion 10.0.130`, `0 Warning / 0 Error`)  
> **Date:** 2026-12-31  
> **Status:** ✅ **Completed & Verified (`0 Warning / 0 Error`)**  
> **Scope:** Item **#5** (Cleanup & UI Refactoring) → **#4** (Generator & Template Quality) → **#1** (Preview / Dry-Run) → **#2** (Database Migration Helper GUI)  
> **Out of Scope (ditunda):** Item **#3** (Offline Secret / ConnectionString Encryptor Tool)

## Status Eksekusi

| Fase | Area | Status | Commit |
|---|---|---|---|
| **Fase 1 (#5)** | Remove unused MAUI boilerplate & align `EntityBuilder` audit tooltips | ✅ Completed | `42566d5` |
| **Fase 2A/2B (#4)** | Smart `Pluralizer`, `PluralNameOverride`, `HasTestsFolder`, & unit test `.sbn` templates | ✅ Completed | `a78171e` |
| **Fase 2C (#4)** | JSON Export/Import entity schema (`.archstudio.json`) via native Windows file dialogs | ✅ Completed | `214784d` |
| **Fase 3 (#1)** | Dry-run `PreviewScaffoldModal` with Generated vs Existing code viewer | ✅ Completed | `5003f74` |
| **Fase 4 (#2)** | EF Core Migration Helper GUI (`ApplicationDbContext` & `IdentityDbContext`) | ✅ Completed | `1676d25` |

---

## Urutan Eksekusi & Alasan Teknis

Kita jalankan dengan urutan **#5 → #4 → #1 → #2** agar setiap fase membangun di atas fondasi yang bersih dan setiap fase bisa di-*commit* secara atomik:

```mermaid
flowchart LR
    P1["Fase 1: #5 Cleanup Boilerplate & UX Polish"] --> P2["Fase 2: #4 Pluralizer, Unit Tests & JSON Schema"]
    P2 --> P3["Fase 3: #1 Preview / Dry-Run Modal"]
    P3 --> P4["Fase 4: #2 EF Core Migration Helper GUI"]
```

---

## Fase 1 — Cleanup Boilerplate & Refactoring UI (Item #5)

**Tujuan:** Menghapus sisa file bawaan template MAUI yang tidak terpakai dan merapikan layout header/sidebar/builder agar siap menampung tombol & modal fitur baru (*Import/Export Schema*, *Migrations*, *Preview*).

### Perubahan File
- **Hapus file sisa template MAUI:**
  - `Components/Pages/Counter.razor`
  - `Components/Pages/Weather.razor`
  - `Components/Layout/NavMenu.razor` & `Components/Layout/NavMenu.razor.css`
  - `Resources/Images/dotnet_bot.svg` *(verifikasi dulu tidak ada referensi aktif)*
- **Perbaiki `Components/UI/EntityBuilder.razor`:**
  - Perbarui tooltip tombol `+ Audit Fields` agar sesuai penamaan `v1.10+` (`CreatedAt, CreatedBy, ModifiedAt, ModifiedBy`, bukan `CreatedAtUtc`/`LastModifiedAtUtc`).
  - Tambahkan input **Plural Name** (dengan placeholder auto-derived dari `Pluralizer` pada Fase 2) dan validasi inline untuk nama entity/property yang kosong atau duplikat.
- **Rapikan `Components/Layout/MainLayout.razor` & `Components/UI/Sidebar.razor`:**
  - Siapkan area toolbar ringkas di header untuk aksi level-workspace: **`Migrations`** dan **`Schema`** (dihubungkan di Fase 2 & 4).
  - Rapikan visual state saat belum ada workspace atau entity yang dipilih (*empty state* lebih jelas dengan tombol cepat `New Solution` / `Open Workspace`).

**Verifikasi:** `dotnet build ArchStudio.csproj` (`0 Warning, 0 Error`) + cek `git grep` tidak ada referensi tersisa ke `Counter`, `Weather`, atau `NavMenu`.

---

## Fase 2 — Peningkatan Kualitas Generator & Template (Item #4)

**Tujuan:** Meningkatkan akurasi penamaan kode hasil generate, melengkapi scaffolding dengan unit test otomatis, dan memungkinkan tim menyimpan/membagikan desain entity dalam format JSON.

### 2A. Perbaikan Pluralisasi & Custom Plural Override
- **File baru:** `Services/Pluralizer.cs`
  - Menangani aturan bahasa Inggris umum secara akurat:
    - `-s`, `-ss`, `-sh`, `-ch`, `-x`, `-z` → `+es` (`Box` → `Boxes`, `Branch` → `Branches`, `Watch` → `Watches`, `Status` → `Statuses`, `Address` → `Addresses`).
    - Konsonan + `-y` → `-ies` (`Category` → `Categories`, `Company` → `Companies`).
    - Vokal + `-y` → `+s` (`Key` → `Keys`, `Day` → `Days`, `Survey` → `Surveys`).
    - Pengecualian umum (`Person` → `People`, `Child` → `Children`, `Index` → `Indices`, `Data` → `Data`).
- **Ubah `Models/EntityModel.cs`:**
  - Tambahkan properti `public string PluralNameOverride { get; set; } = string.Empty;`
  - `EntityNamePlural` mengembalikan `PluralNameOverride` jika diisi, selain itu `Pluralizer.Pluralize(EntityName)`.

### 2B. Scaffolding Otomatis Unit Tests (Optional Layer)
- **Template baru:**
  - `Templates/Tests/DomainEntityTests.sbn` → `tests/{ns}.Domain.UnitTests/Entities/{Entity}Tests.cs`
    - Menguji `Create(...)` dengan argumen valid (termasuk cek domain event jika ada) serta pengujian dasar validasi string kosong/angka negatif.
  - `Templates/Tests/CreateCommandValidatorTests.sbn` → `tests/{ns}.Application.UnitTests/Features/{Plural}/Commands/Create{Entity}/Create{Entity}CommandValidatorTests.cs`
    - Menguji `ShouldHaveValidationErrorFor` / `ShouldNotHaveValidationErrorFor` mengikuti aturan `CreateCommandValidator.sbn` (`NotEmpty`, `MaximumLength`, `GreaterThanOrEqualTo(0)`).
- **Ubah `Models/ScaffoldOptions.cs`, `Services/CodeGenerator.cs`, `Components/UI/LayerSelector.razor`:**
  - Tambah flag `GenerateUnitTests` (`default: true` ketika folder `tests/` terdeteksi di workspace).
  - Tambahkan deteksi `AppState.HasTestsFolder` (selaras dengan deteksi `HasWebUIProject` yang sudah ada untuk proyek `--include-tests false`).
  - Tambahkan grup accordion **`Tests`** di `LayerSelector.razor` (otomatis nonaktif jika workspace tidak punya folder `tests/`).

### 2C. Save / Load Entity Schema (JSON)
- **File baru:** `Services/SchemaStorageService.cs`
  - Serialize/deserialize `List<EntityModel>` atau single `EntityModel` ke JSON rapi (`System.Text.Json`, `WriteIndented = true`, versi format `schemaVersion: 1`).
  - Gunakan native file dialog Windows (`FileSavePicker` & `FileOpenPicker` via `Services/WindowsFilePicker.cs`, mengikuti pola `InitializeWithWindow.Initialize(picker, hwnd)` yang sudah terbukti berjalan di `win-x64` unpackaged).
- **UI:**
  - Tombol **Export JSON** & **Import JSON** di `Sidebar.razor` (export seluruh entity workspace).
  - Validasi aman saat import (konfirmasi *Merge* atau *Replace* daftar entity, serta pesan error ramah bila JSON tidak valid).

**Verifikasi:**
- Build `ArchStudio.csproj` (`0 Warning, 0 Error`).
- Uji scaffold entity (misal `Branch`, `Key`, `Category`) ke folder temp proyek `CleanArchitechtureTemplateSolution`, lalu jalankan `dotnet test` pada proyek hasil scaffold untuk memastikan test hasil generate langsung lulus 100%.

---

## Fase 3 — Preview / Dry-Run Code Sebelum Scaffold (Item #1)

**Tujuan:** Memberi visibilitas penuh kepada developer terhadap **file apa saja yang akan dibuat/ditimpa/dilewati** dan **kode yang dihasilkan** sebelum menulis satu byte pun ke disk.

### Perubahan File
- **Ubah `Services/CodeGenerator.cs`:**
  - Ekstrak metode `GeneratePreviewAsync(workspacePath, rootNamespace, entity, options, overwriteExisting)` yang me-render seluruh template `.sbn` **di memori tanpa menulis file**, dan mengembalikan `List<ScaffoldPreviewItem>`:
    - `RelativePath`
    - `Content` *(hasil render template)*
    - `ExistingContent` *(isi file saat ini di disk jika sudah ada, untuk badge & perbandingan)*
    - `Action` enum: `Create` (hijau), `Overwrite` (oranye), `Skip` (abu-abu), `Inject` (biru — untuk ringkasan Roslyn `DbContext`, `Permissions`, `DI`, `NavMenu`).
    - `Error` *(bila ada syntax error Scriban)*
  - Untuk Roslyn injection (`IApplicationDbContext`, `ApplicationDbContext`, `Permissions.cs`, `Persistence/DependencyInjection.cs`, `WebUI/Program.cs`, `NavMenu.razor`), tampilkan status `Inject` beserta snippet baris yang akan disisipkan (tanpa memodifikasi disk).
- **File baru:** `Components/UI/PreviewScaffoldModal.razor`
  - Layout 2 kolom (master-detail):
    - **Kiri:** Daftar file dikelompokkan dengan badge status (`CREATE`, `OVERWRITE`, `SKIP`, `INJECT`) + ringkasan hitungan di header (misal: `18 Create · 2 Overwrite · 4 Inject`).
    - **Kanan:** Viewer kode monospace (`<pre><code>`) dengan tombol **Copy**, toggle **`Preview vs Existing`** (untuk file berstatus `OVERWRITE`), serta nomor baris ringan.
  - **Footer:** Checkbox `Overwrite Existing Files` (sinkron dengan `LayerSelector`), tombol **Cancel**, dan tombol **Confirm & Write Files**.
- **Ubah `Components/UI/LayerSelector.razor`:**
  - Tombol utama **`Run Scaffold`** langsung membuka `PreviewScaffoldModal` (menggantikan modal konfirmasi teks polos yang lama).
  - Jika user mengklik **Confirm & Write Files**, proses penulisan langsung memakai alur `ScaffoldAsync` (termasuk log terminal seperti biasa).

**Verifikasi:**
- Pastikan membuka Preview & menekan Cancel **tidak mengubah** file apa pun di workspace (cek `git status` workspace target tetap bersih).
- Pastikan file `OVERWRITE` menampilkan kedua isi (*Generated* vs *Existing*).

---

## Fase 4 — Database Migration Helper GUI (Item #2)

**Tujuan:** Memudahkan developer menjalankan alur **multi-`DbContext` (`ApplicationDbContext` & `IdentityDbContext`)** langsung dari ArchStudio tanpa mengetik perintah `dotnet ef` panjang secara manual — selaras 100% dengan panduan `InitApplicationDbContext` & `InitIdentity` pada template `v1.11.1+`.

### Perubahan File
- **File baru:** `Services/EfMigrationService.cs`
  - **Auto-detect workspace:**
    - Deteksi ketersediaan `src/Infrastructure/{ns}.Infrastructure.Persistence`, `src/Infrastructure/{ns}.Infrastructure.Identity`, dan `src/Presentation/{ns}.WebAPI`.
    - Deteksi apakah `dotnet ef` tersedia (`dotnet ef --version`) dengan pesan instalasi ramah (`dotnet tool install --global dotnet-ef`) bila belum terpasang.
    - Deteksi daftar file migration eksisting di folder `Migrations/` masing-masing project (untuk mengetahui apakah `InitApplicationDbContext` / `InitIdentity` sudah ada atau belum).
  - **Eksekusi proses aman (`ProcessStartInfo.ArgumentList`, bukan string shell interpolation):**
    - `AddMigrationAsync(context, migrationName)` → `dotnet ef migrations add <Name> --project ... --startup-project ... --context <Context>`
    - `UpdateDatabaseAsync(context)` → `dotnet ef database update --project ... --startup-project ... --context <Context>`
    - `ListMigrationsAsync(context)` → `dotnet ef migrations list ...`
    - Streaming output stdout/stderr real-time ke UI melalui callback `Action<string>`.
- **File baru:** `Components/UI/MigrationHelperModal.razor`
  - Dibuka dari tombol **`Migrations`** di `MainLayout.razor` header (aktif saat workspace sudah terbuka).
  - **2 Tab / Selector `DbContext`:**
    1. **`ApplicationDbContext`** *(Persistence — default migration name: `InitApplicationDbContext` jika folder `Migrations/` kosong, atau `Add{ActiveEntity}` bila sudah ada).*
    2. **`IdentityDbContext`** *(Identity — default migration name: `InitIdentity` jika folder `Migrations/` kosong).*
  - **Aksi Utama:**
    - Input nama migration (validasi alfanumerik/underscore C# identifier) + tombol **`Add Migration`**.
    - Tombol **`Update Database`** (per context) + tombol cepat **`Update Both Databases`**.
    - **CLI Command Preview** (menampilkan perintah `dotnet ef` persis yang dijalankan, plus tombol Copy).
    - **Live Output Console** (streaming log stdout/stderr + status sukses/gagal).
- **Dokumentasi:**
  - Perbarui `README.md` & `User_Guide.md` untuk menjelaskan keempat fitur baru ini.

**Verifikasi:**
- Build `ArchStudio.csproj` (`0 Warning, 0 Error`).
- Uji deteksi `dotnet ef`, validasi nama migration, dan eksekusi `Add Migration` + `Update Database` pada workspace SQLite lokal hasil `dotnet new cleanarch -db sqlite`.

---

## Rencana Commit Atomik

1. `refactor(ui): remove unused MAUI template pages and align EntityBuilder audit tooltips` *(Fase 1 — #5)*
2. `feat(generator): add smart Pluralizer, custom plural override, and optional unit test scaffolding` *(Fase 2A & 2B — #4)*
3. `feat(schema): add JSON Export/Import entity schema support via native file dialogs` *(Fase 2C — #4)*
4. `feat(preview): add dry-run PreviewScaffoldModal with existing-file comparison before writing` *(Fase 3 — #1)*
5. `feat(migrations): add EF Core Migration Helper GUI for ApplicationDbContext and IdentityDbContext` *(Fase 4 — #2)*
6. `docs: update README and User_Guide for ArchStudio enhancements`

---

## Keputusan Default

1. **Default Unit Tests:** `GenerateUnitTests` **aktif (`true`)** secara default saat workspace memiliki folder `tests/`.
2. **Alur Tombol Utama:** Tombol **`Run Scaffold`** di panel kanan langsung membuka **`Preview & Confirm Modal`** (menggantikan modal konfirmasi teks polos yang lama), sehingga preview selalu terlihat sebelum file ditulis.
3. **Nama File Schema:** Export JSON menggunakan ekstensi **`.archstudio.json`** (plain JSON UTF-8 agar mudah di-*diff* di Git).
