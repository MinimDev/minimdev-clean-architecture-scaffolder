# Implementation Plan — ArchStudio IDE v1.3.0

> **Target Repo:** `minimdev-clean-architecture-scaffolder`  
> **Goal:** Mengubah layout **MinimDev ArchStudio** dari *form-based scaffolder* menjadi **IDE Studio** yang rapi, lega, konsisten secara visual, dan siap untuk **membuka serta mengedit file project (`.cs`, `.razor`, `.json`, `.yml`, `.md`)** langsung di dalam aplikasi.

---

## Arsitektur Layout Baru

```text
┌────────────────────────────────────────────────────────────────────────────┐
│ [Logo] ArchStudio · MyCompany.CleanApp    [▶ Run] [🔨 Build] [▾ https] [☀] │ ← Top Bar (44px)
├──┬───────────────────┬──────────────────────────────────┬──────────────────┤
│🧱│ EXPLORER /        │ [AppSetting (Design)] [Product.cs •]              │ ← Multi-Tab Bar
│📁│ ENTITIES          ├──────────────────────────────────┼──────────────────┤
│🏷│                   │                                  │ RIGHT INSPECTOR  │
│🗄│  Sidebar Panel    │   Entity Designer  ATAU          │ (Contextual)     │
│  │  (Resizable)      │   Embedded Code Editor           │ • Generate Layers│
│  │                   │   (Syntax Highlight + Ctrl+S)    │ • Quick Actions  │
│  ├───────────────────┴──────────────────────────────────┴──────────────────┤
│  │ OUTPUT  |  BUILD (0)  |  WEBAPI  |  WEBUI  |  MIGRATIONS          [▲/▼] │ ← Bottom Drawer
│  │ > Ready.                                                                │   (Resizable H)
├──┴─────────────────────────────────────────────────────────────────────────┤
│ ● Ready · MyCompany.CleanApp · SQL Server · 5 Entities · 0 Enums    v1.3.0 │ ← Status Bar (24px)
└────────────────────────────────────────────────────────────────────────────┘
```

---

## Fase Eksekusi (Bertahap & Aman)

### Fase 1 — IDE Shell, Bottom Drawer & Polish (Quick Wins)
1. **Unified Bottom Drawer (`Components/UI/BottomDrawer.razor` + `Services/OutputBusService.cs`)**
   - Pindahkan `Terminal Log` keluar dari panel kanan (`LayerSelector.razor`) ke **drawer bawah full-width** yang bisa di-resize vertikal dan di-collapse.
   - Tab terpadu: **`Output` (Scaffold)**, **`Build` (Error/Warning count badge)**, **`WebAPI`**, **`WebUI`**, **`Migrations`**.
   - Tombol **`Clear`**, **`Copy`**, dan klik baris error build (`file.cs(line,col)`) untuk langsung membuka file di tab editor (diaktifkan pada Fase 3).
2. **Status Bar Bawah (`Components/UI/StatusBar.razor`)**
   - Tinggi `24px`, menampilkan: status service (`● Ready` / `● Running`), nama workspace, jumlah Entity & Enum, tombol cepat `Updates`, dan versi aplikasi.
   - Merapikan **Top Bar** (`MainLayout.razor`) agar fokus pada aksi utama (`Run`, `Build`, `Migrations`, `Theme`).
3. **Perbaikan & Perampingan `EntityBuilder.razor`**
   - Perbaiki bug chip token pada [EntityBuilder.razor](file:///d:/MPR/Dev%20REV/OneVision/minimdev-clean-architecture-scaffolder/Components/UI/EntityBuilder.razor#L100-L115) (`{{ "{{" }} EntityName }}` → `EntityName: AppSetting`).
   - Jadikan blok `Inherit from Base Entity` **ringkas / collapsible** agar tabel `Properties` langsung mendapat ruang vertikal maksimal.
   - Tambahkan **Reserved / Core Entity Badge** (`🔒 Core Entity`) untuk `AppSetting`, `AuditLog`, `Notification`, `ApplicationUser`, `RefreshToken` dengan peringatan sebelum overwrite.
4. **Konsistensi Ikon Monoline**
   - Siapkan helper komponen kecil (`Components/UI/StudioIcon.razor`) dengan SVG monoline bersih (gaya Lucide) untuk ikon navigasi utama (Activity Rail, Header, File Tree, Status Bar) menggantikan emoji warna-warni.

---

### Fase 2 — Activity Rail & File Explorer
1. **Activity Rail (`44px` vertikal kiri)**
   - 4 tombol utama:
     - **Entities** (daftar entity + filter + `New Entity` + Import/Export JSON)
     - **Explorer** (pohon file workspace)
     - **Enums** (panel/modal manajemen enum)
     - **Migrations** (panel ringkas `ApplicationDbContext` / `IdentityDbContext`)
2. **Workspace File Explorer (`Services/WorkspaceFileService.cs` + `Components/UI/FileExplorerPanel.razor`)**
   - Lazy-load pohon direktori workspace aktif (`src/`, `tests/`, file root seperti `*.slnx`, `docker-compose.yml`, `README.md`).
   - Otomatis sembunyikan folder bising (`bin/`, `obj/`, `.git/`, `.vs/`, `node_modules/`).
   - Mendukung aksi dasar: **Open File**, **New File**, **Rename**, **Delete** (dengan konfirmasi aman).
   - Warna/ikon pembeda per ekstensi (`.cs`, `.razor`, `.json`, `.csproj`, `.yml`, `.md`, `.sql`).

---

### Fase 3 — Multi-Tab Workspace & Embedded Code Editor
1. **Tab State (`Services/EditorTabService.cs`)**
   - Kelola daftar tab terbuka:
     - Tab **Designer** (`AppSetting`, `Warehouse`, ...)
     - Tab **File Kode** (`Product.cs`, `Warehouses.razor`, `appsettings.Development.json`, ...)
   - Mendukung penanda **dirty (`•`)**, konfirmasi tutup tab yang belum disimpan, serta *middle-click close*.
2. **Embedded Code Editor (`Components/UI/CodeEditorPane.razor`)**
   - Integrasi **Monaco Editor** (atau alternatif ringan **CodeMirror 6** yang di-bundle lokal di `wwwroot/lib/` agar **100% bekerja offline** di MAUI Blazor Hybrid!).
   - Fitur inti: syntax highlighting (`csharp`, `razor`, `json`, `xml`, `yaml`, `markdown`, `sql`), sinkronisasi tema **Dark / Light**, nomor baris, dan shortcut **`Ctrl+S`** untuk menyimpan langsung ke disk.
3. **Integrasi Lintas Fitur**
   - Setelah scaffold selesai, file yang baru dibuat di tab `Output` bisa langsung **diklik untuk dibuka** di Code Editor.
   - Baris error di tab `Build` (`path/File.cs(12,5): error CS...`) bisa **diklik untuk lompat ke file & baris** error.

---

## Rencana Verifikasi
1. **Build Verification**: `dotnet build ArchStudio.csproj -c Release --no-restore` harus **`0 Warning(s), 0 Error(s)`** di setiap fase.
2. **Uji Manual**:
   - Resize vertikal **Bottom Drawer** & horizontal **Sidebar / Right Panel** (cursor native Windows `↕` dan `↔` mulus).
   - Cek **Dark & Light Mode** kontras penuh pada seluruh panel, tab, drawer, dan editor.
   - Buka, edit, simpan (`Ctrl+S`) file `.cs` & `appsettings.Development.json` di **Code Editor**, lalu jalankan **`Build`** dari Bottom Drawer untuk memverifikasi perubahan terbaca.
3. **Git Hygiene**: 1 commit per fase agar mudah di-review & di-rollback bila perlu.

---

## Keputusan yang Perlu Konfirmasi
1. Untuk **Embedded Code Editor** (Fase 3), pilih **Monaco Editor** (seperti VS Code, fitur lengkap, bundle ±4–5 MB) atau **CodeMirror 6** (sangat ringan & cepat startup, bundle ±400 KB)? keduanya bisa berjalan **100% offline** di `wwwroot/lib/`.
2. Apakah **perubahan yang belum di-commit saat ini** (perbaikan `RunProjectModal`, resizable panel, `NativeCursorService`) mau **di-commit dulu** sebelum mulai Fase 1?
