using System.Diagnostics;
using System.Runtime.InteropServices;

const string RepoReleasesUrl = "https://github.com/MinimDev/minimdev-clean-architecture-scaffolder/releases/latest";
const string InstallerAssetUrl = "https://github.com/MinimDev/minimdev-clean-architecture-scaffolder/releases/latest/download/MinimDevArchStudio-win-Setup.exe";

if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
{
    Console.Error.WriteLine("MinimDev ArchStudio is currently a Windows desktop application (win-x64).");
    Console.Error.WriteLine($"Releases: {RepoReleasesUrl}");
    return 1;
}

var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
var velopackExe = Path.Combine(localAppData, "MinimDevArchStudio", "current", "ArchStudio.exe");
var legacyExe = Path.Combine(localAppData, "MinimDevArchStudio", "ArchStudio.exe");
var installedExe = File.Exists(velopackExe) ? velopackExe : (File.Exists(legacyExe) ? legacyExe : null);

var forceInstall = args.Contains("--install", StringComparer.OrdinalIgnoreCase)
                   || args.Contains("--update", StringComparer.OrdinalIgnoreCase);

if (args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase))
{
    var updateExe = Path.Combine(localAppData, "MinimDevArchStudio", "Update.exe");
    if (File.Exists(updateExe))
    {
        Console.WriteLine("Launching ArchStudio uninstaller...");
        Process.Start(new ProcessStartInfo(updateExe, "--uninstall") { UseShellExecute = true });
        return 0;
    }

    Console.WriteLine("ArchStudio desktop app is not installed. You can also remove this launcher with:");
    Console.WriteLine("  dotnet tool uninstall -g Minimdev.ArchStudio");
    return 0;
}

if (installedExe is not null && !forceInstall)
{
    Console.WriteLine($"Launching MinimDev ArchStudio: {installedExe}");
    Process.Start(new ProcessStartInfo(installedExe) { UseShellExecute = true });
    return 0;
}

Console.WriteLine(forceInstall
    ? "Downloading latest MinimDev ArchStudio installer..."
    : "MinimDev ArchStudio is not installed yet. Downloading the official Windows installer...");

try
{
    using var http = new HttpClient();
    http.DefaultRequestHeaders.UserAgent.ParseAdd("Minimdev-ArchStudio-Tool/1.1.0");

    var tempSetup = Path.Combine(Path.GetTempPath(), "MinimDevArchStudio-win-Setup.exe");
    using (var response = await http.GetAsync(InstallerAssetUrl, HttpCompletionOption.ResponseHeadersRead))
    {
        response.EnsureSuccessStatusCode();
        await using var fs = File.Create(tempSetup);
        await response.Content.CopyToAsync(fs);
    }

    Console.WriteLine("Starting installer...");
    Process.Start(new ProcessStartInfo(tempSetup) { UseShellExecute = true });
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Could not download installer automatically: {ex.Message}");
    Console.Error.WriteLine($"Please download manually from: {RepoReleasesUrl}");
    return 1;
}
