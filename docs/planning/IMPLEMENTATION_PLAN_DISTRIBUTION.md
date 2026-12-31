# Implementation Plan — Publishing & Auto-Update Distribution (`ArchStudio`)

> **Target Repo:** `minimdev-clean-architecture-scaffolder`  
> **Goal:** Distribusi **MinimDev ArchStudio** agar user bisa **Install, Uninstall, dan Update** dengan mudah melalui **NuGet.org** dan/atau **Windows Desktop Installer**.  
> **Status:** ✅ **Completed & Verified (`0 Warning / 0 Error` · Tool `.nupkg` 21.5 KB)**

---

## Catatan Penting Arsitektur (NuGet + Desktop App)

NuGet.org pada dasarnya dibuat untuk **library & `.NET Tool`**, sedangkan **ArchStudio** adalah aplikasi **Windows GUI Desktop (MAUI Blazor Hybrid + WinUI 3 + Windows App SDK)**. Karena itu digunakan strategi **Hybrid** 2 jalur:

- **Jalur A — Desktop Installer + Auto-Update (`Velopack` via GitHub Releases):** Installer `MinimDevArchStudio-win-Setup.exe` (tanpa Admin), shortcut Start Menu, **Add/Remove Programs (Uninstall)**, dan **in-app auto-update** delta.
- **Jalur B — NuGet `.NET Global Tool` (`Minimdev.ArchStudio`):** Launcher ringan (< 500 KB) di NuGet.org sehingga developer bisa `dotnet tool install -g Minimdev.ArchStudio`, `update -g`, `uninstall -g`, dan jalankan `archstudio`.

---

## Fase Eksekusi

1. **Fase 1 — Metadata & `.gitignore`:** Sinkronisasi versi `1.1.0`, license `MIT`, repository URL, serta ignore `publish/`, `Releases/`, `artifacts/`, `*.nupkg`.
2. **Fase 2 — Velopack Installer & Auto-Update:** Tambah paket `Velopack`, hook `VelopackApp.Build().Run()` di `Platforms/Windows/Program.cs`, layanan `Services/AppUpdateService.cs`, dan tombol/banner update di `MainLayout.razor`.
3. **Fase 3 — `.NET Global Tool` Launcher:** Proyek `tools/Minimdev.ArchStudio.Tool/` (`PackAsTool=true`, `ToolCommandName=archstudio`, `PackageId=Minimdev.ArchStudio`).
4. **Fase 4 — CI/CD GitHub Actions:** `.github/workflows/release.yml` otomatis build installer + GitHub Release + `dotnet nuget push` via **NuGet Trusted Publishing (OIDC / `NuGet/login@v1`)** saat tag `v*` di-push (tanpa perlu secret `NUGET_API_KEY` jangka panjang).
5. **Fase 5 — Dokumentasi:** Update `README.md` dengan 3 opsi instalasi, update, dan uninstall.
