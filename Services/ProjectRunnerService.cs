using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArchStudio.Services;

public enum RunServiceState
{
    Stopped,
    Starting,
    Running,
    Error
}

public record RunnerLogEntry(string Service, string Line, bool IsError, DateTime Timestamp);

public class ManagedProjectProcess
{
    public string Name { get; }
    public RunServiceState State { get; set; } = RunServiceState.Stopped;
    public string? ActiveUrl { get; set; }
    public int? ProcessId { get; set; }
    public Process? Process { get; set; }

    public ManagedProjectProcess(string name) => Name = name;
}

public class ProjectRunnerService : IDisposable
{
    private const int MaxLogLines = 600;
    private static readonly Regex ListeningUrlRegex = new(
        @"Now listening on:\s*(https?://[^\s]+)",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly object _lock = new();
    private readonly List<RunnerLogEntry> _logs = new();

    public ManagedProjectProcess WebApi { get; } = new("WebAPI");
    public ManagedProjectProcess WebUI { get; } = new("WebUI");

    public bool IsAnyRunning =>
        WebApi.State is RunServiceState.Starting or RunServiceState.Running ||
        WebUI.State is RunServiceState.Starting or RunServiceState.Running;

    public event Action? OnChanged;

    public IReadOnlyList<RunnerLogEntry> GetLogs(string? serviceFilter = null)
    {
        lock (_lock)
        {
            return string.IsNullOrEmpty(serviceFilter) || serviceFilter == "All"
                ? _logs.ToList()
                : _logs.Where(l => l.Service == serviceFilter).ToList();
        }
    }

    public void ClearLogs()
    {
        lock (_lock) _logs.Clear();
        NotifyChanged();
    }

    public string GetProjectPath(string workspacePath, string rootNamespace, string service)
        => Path.Combine(workspacePath, "src", "Presentation", $"{rootNamespace}.{service}");

    public string? GetConfiguredWebUiApiBaseUrl(string workspacePath, string rootNamespace)
    {
        try
        {
            var webUiDir = GetProjectPath(workspacePath, rootNamespace, "WebUI");
            foreach (var fileName in new[] { "appsettings.Development.json", "appsettings.json" })
            {
                var path = Path.Combine(webUiDir, fileName);
                if (!File.Exists(path)) continue;
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("ApiBaseUrl", out var prop) && prop.ValueKind == JsonValueKind.String)
                {
                    var val = prop.GetString();
                    if (!string.IsNullOrWhiteSpace(val)) return val;
                }
            }
        }
        catch { }
        return null;
    }

    public List<string> GetAvailableProfiles(string projectDir)
    {
        var profiles = new List<string>();
        try
        {
            var launchSettings = Path.Combine(projectDir, "Properties", "launchSettings.json");
            if (!File.Exists(launchSettings)) return profiles;
            using var doc = JsonDocument.Parse(File.ReadAllText(launchSettings));
            if (doc.RootElement.TryGetProperty("profiles", out var profObj) && profObj.ValueKind == JsonValueKind.Object)
            {
                foreach (var p in profObj.EnumerateObject())
                    profiles.Add(p.Name);
            }
        }
        catch { }
        return profiles;
    }

    public async Task StartAsync(string workspacePath, string rootNamespace, string service, string profile)
    {
        var target = service == "WebUI" ? WebUI : WebApi;
        if (target.State is RunServiceState.Starting or RunServiceState.Running)
            return;

        var projectDir = GetProjectPath(workspacePath, rootNamespace, service);
        if (!Directory.Exists(projectDir))
        {
            target.State = RunServiceState.Error;
            AddLog(service, $"Project directory not found: {projectDir}", true);
            NotifyChanged();
            return;
        }

        target.State = RunServiceState.Starting;
        target.ActiveUrl = null;
        NotifyChanged();

        var availableProfiles = GetAvailableProfiles(projectDir);
        var chosenProfile = availableProfiles.Contains(profile, StringComparer.OrdinalIgnoreCase)
            ? availableProfiles.First(p => p.Equals(profile, StringComparison.OrdinalIgnoreCase))
            : availableProfiles.FirstOrDefault();

        var args = new List<string> { "run", "--project", projectDir };
        if (!string.IsNullOrEmpty(chosenProfile))
        {
            args.Add("--launch-profile");
            args.Add(chosenProfile);
        }

        AddLog(service, $"Starting: dotnet {string.Join(' ', args)}", false);

        try
        {
            var psi = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = workspacePath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            var proc = Process.Start(psi)
                ?? throw new InvalidOperationException($"Failed to start {service}.");

            target.Process = proc;
            target.ProcessId = proc.Id;

            proc.OutputDataReceived += (_, e) => HandleOutput(target, e.Data, false);
            proc.ErrorDataReceived += (_, e) => HandleOutput(target, e.Data, true);
            proc.EnableRaisingEvents = true;
            proc.Exited += (_, _) =>
            {
                target.Process = null;
                target.ProcessId = null;
                if (target.State != RunServiceState.Stopped)
                {
                    target.State = proc.ExitCode == 0 ? RunServiceState.Stopped : RunServiceState.Error;
                    AddLog(service, $"Exited with code {proc.ExitCode}.", proc.ExitCode != 0);
                }
                NotifyChanged();
            };

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            NotifyChanged();
        }
        catch (Exception ex)
        {
            target.State = RunServiceState.Error;
            target.Process = null;
            target.ProcessId = null;
            AddLog(service, $"Start error: {ex.Message}", true);
            NotifyChanged();
        }

        await Task.CompletedTask;
    }

    public void Stop(string service)
    {
        var target = service == "WebUI" ? WebUI : WebApi;
        var proc = target.Process;
        target.State = RunServiceState.Stopped;
        target.ActiveUrl = null;
        target.Process = null;
        target.ProcessId = null;

        if (proc != null)
        {
            try
            {
                if (!proc.HasExited)
                    proc.Kill(entireProcessTree: true);
            }
            catch { }
            finally
            {
                try { proc.Dispose(); } catch { }
            }
            AddLog(service, "Stopped.", false);
        }

        NotifyChanged();
    }

    public void StopAll()
    {
        Stop("WebUI");
        Stop("WebAPI");
    }

    public void OpenInBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch { }
    }

    private void HandleOutput(ManagedProjectProcess target, string? line, bool isError)
    {
        if (string.IsNullOrEmpty(line)) return;

        AddLog(target.Name, line, isError);

        if (target.State == RunServiceState.Starting)
        {
            var match = ListeningUrlRegex.Match(line);
            if (match.Success)
            {
                target.ActiveUrl = match.Groups[1].Value.TrimEnd('/');
                target.State = RunServiceState.Running;
            }
            else if (line.Contains("WebAPI URL", StringComparison.OrdinalIgnoreCase) ||
                     line.Contains("WebUI URL", StringComparison.OrdinalIgnoreCase))
            {
                var urlMatch = Regex.Match(line, @"https?://[^\s]+");
                if (urlMatch.Success)
                {
                    target.ActiveUrl = urlMatch.Value.TrimEnd('/');
                    target.State = RunServiceState.Running;
                }
            }
            else if (line.Contains("Application started.", StringComparison.OrdinalIgnoreCase))
            {
                target.State = RunServiceState.Running;
            }
        }

        NotifyChanged();
    }

    private void AddLog(string service, string line, bool isError)
    {
        lock (_lock)
        {
            _logs.Add(new RunnerLogEntry(service, line, isError, DateTime.Now));
            if (_logs.Count > MaxLogLines)
                _logs.RemoveRange(0, _logs.Count - MaxLogLines);
        }
    }

    private void NotifyChanged() => OnChanged?.Invoke();

    public void Dispose()
    {
        StopAll();
    }
}
