# Implementation Plan — ArchStudio v1.2.0

> **Target Repo:** `minimdev-clean-architecture-scaffolder`  
> **Goal:** Meningkatkan reliabilitas hasil scaffold, mempercepat alur dev-loop dengan menjalankan & memverifikasi project langsung dari **MinimDev ArchStudio**, serta menambah dukungan multi-entity & enum visual.

---

## Ringkasan Fitur & Urutan Fase

| Fase | Fitur | Prioritas | Estimasi File Baru / Ubah |
|---|---|---|---|
| **Fase 1** | **#3** Banner Error Template yang Jelas & **#2** Auto-Verify Build | Tinggi | `Services/SolutionBuildService.cs`, `Components/UI/LayerSelector.razor`, `MauiProgram.cs` |
| **Fase 2** | **#6** Sync `ApiBaseUrl` (`http` / `https`) di New Solution Wizard | Menengah | `Components/UI/NewSolutionModal.razor` |
| **Fase 3** | **#7** Run Project (`WebAPI` & `WebUI`) langsung dari ArchStudio | Tinggi (Baru) | `Services/ProjectRunnerService.cs`, `Components/UI/RunProjectModal.razor`, `Components/Layout/MainLayout.razor`, `MauiProgram.cs` |
| **Fase 4** | **#5** Batch Scaffold (*Generate All* urut FK) | Menengah | `Services/CodeGenerator.cs`, `Components/UI/Sidebar.razor`, `Components/UI/BatchScaffoldModal.razor` |
| **Fase 5** | **#4** Enum Builder Visual + Dropdown `MudSelect` | Menengah | `Models/EnumModel.cs`, `Templates/Domain/Enum.sbn`, `Components/UI/EnumBuilderModal.razor`, `Services/AppState.cs`, `Templates/WebUI/CreateDialog.sbn`, `Templates/WebUI/EditDialog.sbn` |

---

## Detail Teknis Per Fase

### Fase 1 — Laporan Error Jelas (#3) & Build Verification (#2)

1. **Banner Ringkasan Error Template (#3)** di [LayerSelector.razor](file:///d:/MPR/Dev%20REV/OneVision/minimdev-clean-architecture-scaffolder/Components/UI/LayerSelector.razor#L267-L304):
   - Simpan list `_lastErrors` (relatif path + pesan error) setiap kali `ConfirmScaffoldAsync` berjalan.
   - Jika `_lastErrors.Count > 0`, tampilkan **banner merah mencolok** tepat di atas area Terminal Log:
     - Ringkasan: `⚠ N file gagal di-generate`
     - Daftar singkat file + pesan error (mis. error Scriban seperti kasus `Warehouses.razor` sebelumnya)
     - Tombol **`📋 Copy Error`** dan **`✕ Dismiss`**.
2. **Service `SolutionBuildService.cs` (#2)**:
   - Jalankan `dotnet build --no-restore` (atau otomatis `dotnet restore` jika `obj/project.assets.json` belum ada, memakai pola yang sama dengan `EfMigrationService`).
   - Parse baris output `error CS...` / `error RZ...` / `Build succeeded` / `Build FAILED`.
   - Tambahkan tombol **`🔨 Build & Verify`** di sebelah tombol `Run Scaffold` (atau di header Terminal Log) dan opsional toggle **"Auto-build after scaffold"** di accordion Post-Scaffold.
   - Daftarkan `builder.Services.AddSingleton<SolutionBuildService>()` di `MauiProgram.cs`.

---

### Fase 2 — Sync `ApiBaseUrl` di New Solution Wizard (#6)

- Pada [NewSolutionModal.razor](file:///d:/MPR/Dev%20REV/OneVision/minimdev-clean-architecture-scaffolder/Components/UI/NewSolutionModal.razor#L107-L205):
  - Tambahkan pilihan **Default Dev Protocol**:
    - `HTTP` → `http://localhost:5136`
    - `HTTPS` → `https://localhost:7253`
  - Setelah `dotnet new cleanarch` selesai, baca & update `src/Presentation/{Name}.WebUI/appsettings.Development.json` (tambahkan/perbarui `"ApiBaseUrl"` sesuai pilihan).
  - Mencegah bug redirect `/login?sessionExpired=true` akibat `307` redirect `HttpClient` saat user menjalankan profil `https` di Visual Studio.

---

### Fase 3 — Run Project Langsung dari ArchStudio (#7)

1. **`Services/ProjectRunnerService.cs` (Singleton)**:
   - Kelola 2 proses terpisah (`WebAPI` dan `WebUI`) dengan `Process` + `CancellationTokenSource`.
   - **Auto-detect launch profile** dari `Properties/launchSettings.json` masing-masing project (`http` vs `https`) beserta URL aktifnya.
   - **Start**:
     - Pastikan `project.assets.json` tersedia (auto-restore bila perlu).
     - Jalankan `dotnet run --project "<path>" --launch-profile <profile>`.
     - Stream `stdout` dan `stderr` ke ring buffer (mis. 500 baris terakhir) dan broadcast event `OnOutput` ke UI.
     - Deteksi URL aktif dari output konsol (mis. `Now listening on:` / banner URL) untuk menampilkan tombol **Open Browser**.
   - **Stop**:
     - Panggil `process.Kill(entireProcessTree: true)` agar tidak meninggalkan proses `dotnet` / `WebAPI.exe` nyangkut (zombie).
   - **Safety saat ArchStudio ditutup**:
     - Implement `IDisposable` + hook shutdown agar seluruh child process otomatis dihentikan saat user menutup aplikasi.
2. **`Components/UI/RunProjectModal.razor`**:
   - Toggle profil **`http`** / **`https`** (plus peringatan otomatis bila `WebUI/appsettings*.json` `ApiBaseUrl` berbeda skema dengan profil `WebAPI`).
   - Tombol **`▶ Start All`**, **`⏹ Stop All`**, serta tombol Start/Stop individual untuk `WebAPI` dan `WebUI`.
   - Badge status live (`Stopped`, `Starting...`, `Running`, `Error`) + tombol cepat:
     - **`🌐 Open WebUI`** (jika `State.HasWebUIProject`)
     - **`📘 Open Scalar API`** (`/scalar/v1`)
     - **`❤️ Health`** (`/health`)
   - Panel **Live Console Output** dengan tab filter (`All` | `WebAPI` | `WebUI`), tombol `Clear`, dan `Copy Log`.
3. **Header Trigger di [MainLayout.razor](file:///d:/MPR/Dev%20REV/OneVision/minimdev-clean-architecture-scaffolder/Components/Layout/MainLayout.razor#L43-L52)**:
   - Tambahkan tombol **`▶ Run`** (berubah menjadi **`🟢 Running`** saat ada service aktif) tepat di sebelah tombol `Migrations`.
   - Daftarkan `builder.Services.AddSingleton<ProjectRunnerService>()` di `MauiProgram.cs`.

---

### Fase 4 — Batch Scaffold Multi-Entity (#5)

1. **Topological Sort FK** di `CodeGenerator.cs`:
   - Urutkan `State.Entities` berdasarkan dependensi `NavigationProperty` (entity induk di-generate lebih dulu daripada entity anak yang menyimpan FK).
   - Jika terdeteksi circular reference, beri peringatan dan tetap lanjutkan dengan urutan asal.
2. **Modal `BatchScaffoldModal.razor`**:
   - Tampilkan checklist entity yang akan di-generate (default semua entity non-workspace / yang dicentang).
   - Tampilkan urutan eksekusi FK dan layer yang dipakai (menggunakan `ScaffoldOptions` aktif saat ini).
   - Saat dieksekusi, tampilkan progress bar per entity (`1/3 Warehouse...`, `2/3 Supplier...`, `3/3 StockItem...`) dan ringkasan error gabungan bila ada.
3. **Trigger**:
   - Tambahkan tombol **`⚡ Generate All`** di `Sidebar.razor` saat `State.Entities.Count > 1`.

---

### Fase 5 — Enum Builder Visual (#4)

1. **Model & State**:
   - Tambah `Models/EnumModel.cs` (`Name`, `List<EnumMemberModel>` dengan `Name` + optional numeric `Value`).
   - Tambah `List<EnumModel> Enums` + helper `AddEnum`, `RemoveEnum` di [AppState.cs](file:///d:/MPR/Dev%20REV/OneVision/minimdev-clean-architecture-scaffolder/Services/AppState.cs).
   - Ikut simpan/muat `Enums` dalam file schema `.archstudio.json` (`SchemaStorageService.cs`).
2. **Template & Code Generation**:
   - Tambah `Templates/Domain/Enum.sbn` → output ke `src/Core/{RootNamespace}.Domain/Enums/{EnumName}.cs`.
   - Di `EntityBuilder.razor` / dropdown tipe data property: gabungkan tipe primitif bawaan + nama enum dari `State.Enums`.
   - Di `Templates/WebUI/CreateDialog.sbn` & `EditDialog.sbn`: deteksi jika tipe property adalah enum, render `<MudSelect>` otomatis dengan `<MudSelectItem>` untuk setiap nilai enum.
3. **UI Modal `EnumBuilderModal.razor`**:
   - Tombol **`Enums`** di `Sidebar.razor` untuk membuat/mengedit/menghapus enum beserta daftar member-nya + tombol **`Generate Enums`**.

---

## Rencana Verifikasi

1. **Build Verification**: `dotnet build ArchStudio.csproj -c Release --no-restore` harus `0 Warning(s), 0 Error(s)` di akhir setiap fase.
2. **Manual End-to-End Test**:
   - Uji **#3**: Simulasi error template → pastikan banner merah & `Copy Error` muncul.
   - Uji **#2**: Jalankan `Build & Verify` pada workspace target valid & tidak valid.
   - Uji **#6**: Buat solution baru dengan opsi `HTTPS` → pastikan `appsettings.Development.json` berisi `"ApiBaseUrl": "https://localhost:7253"`.
   - Uji **#7**: Start `WebAPI` + `WebUI` dari ArchStudio, pastikan Scalar & WebUI bisa dibuka, Stop mematikan seluruh proses (`tasklist` bersih), dan tidak ada zombie process saat ArchStudio ditutup.
   - Uji **#5**: Batch scaffold 2–3 entity berelasi FK (`Category` → `Item`).
   - Uji **#4**: Buat enum `WarehouseStatus` → gunakan pada `Warehouse` → pastikan `Domain/Enums/WarehouseStatus.cs` dan `<MudSelect>` ter-generate.
3. **Git Hygiene**: Pecah menjadi 1 commit per fase agar mudah di-review dan tidak menumpuk commit kecil-kecil.

---

## Keputusan yang Perlu Konfirmasi
1. Untuk **#7 Run Project**, apakah Anda ingin **menjalankan `WebAPI` dan `WebUI` langsung di dalam panel log ArchStudio** (default rencana ini), atau ada opsi tambahan *Open in External Terminal*?
2. Apakah perubahan logo & commit `v1.1.1` yang tertunda mau **di-commit dulu** sebelum mulai Fase 1?
