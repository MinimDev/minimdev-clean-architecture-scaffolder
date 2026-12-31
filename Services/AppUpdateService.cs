using Velopack;
using Velopack.Sources;

namespace ArchStudio.Services;

public record UpdateCheckResult(bool IsInstalledViaVelopack, bool HasUpdate, string? TargetVersion, string? Message);

/// <summary>
/// Checks and applies desktop updates from GitHub Releases using Velopack.
/// </summary>
public class AppUpdateService
{
    private const string RepoUrl = "https://github.com/MinimDev/minimdev-clean-architecture-scaffolder";

    private readonly UpdateManager _updateManager;
    private UpdateInfo? _pendingUpdate;

    public AppUpdateService()
    {
        _updateManager = new UpdateManager(new GithubSource(RepoUrl, accessToken: null, prerelease: false));
    }

    public bool IsInstalled => _updateManager.IsInstalled;

    public string CurrentVersion => _updateManager.CurrentVersion?.ToString() ?? "1.1.0 (dev)";

    public async Task<UpdateCheckResult> CheckForUpdatesAsync()
    {
        if (!_updateManager.IsInstalled)
        {
            return new UpdateCheckResult(
                IsInstalledViaVelopack: false,
                HasUpdate: false,
                TargetVersion: null,
                Message: "Running from source/portable build. Auto-update is active when installed via Setup.exe.");
        }

        try
        {
            var info = await _updateManager.CheckForUpdatesAsync();
            if (info is null)
            {
                return new UpdateCheckResult(true, false, null, $"Up to date (v{CurrentVersion}).");
            }

            _pendingUpdate = info;
            return new UpdateCheckResult(true, true, info.TargetFullRelease.Version.ToString(), $"Update v{info.TargetFullRelease.Version} is available!");
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(true, false, null, $"Update check failed: {ex.Message}");
        }
    }

    public async Task DownloadAndRestartAsync(Action<int>? onProgress = null)
    {
        if (_pendingUpdate is null || !_updateManager.IsInstalled)
            return;

        await _updateManager.DownloadUpdatesAsync(_pendingUpdate, progress => onProgress?.Invoke(progress));
        _updateManager.ApplyUpdatesAndRestart(_pendingUpdate);
    }
}
