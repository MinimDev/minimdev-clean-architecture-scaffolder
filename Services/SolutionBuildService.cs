using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ArchStudio.Services;

public record SolutionBuildResult(
    bool Success,
    int ExitCode,
    int ErrorCount,
    int WarningCount,
    List<string> Errors,
    string RawOutput);

public class SolutionBuildService
{
    private static readonly Regex ErrorLineRegex = new(
        @":\s*error\s+[A-Z]+\d+\s*:",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private static readonly Regex WarningLineRegex = new(
        @":\s*warning\s+[A-Z]+\d+\s*:",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public async Task<SolutionBuildResult> BuildWorkspaceAsync(
        string workspacePath,
        Action<string>? onOutput = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(workspacePath) || !Directory.Exists(workspacePath))
        {
            return new SolutionBuildResult(false, -1, 1, 0, ["Workspace folder does not exist."], string.Empty);
        }

        // Auto-restore if no project.assets.json exists in any src project
        var hasAssets = Directory.GetFiles(workspacePath, "project.assets.json", SearchOption.AllDirectories).Length > 0;
        var extraArgs = hasAssets ? new[] { "build", "--no-restore", "-v", "minimal" } : new[] { "build", "-v", "minimal" };

        var target = FindBuildTarget(workspacePath);
        var args = string.IsNullOrEmpty(target) ? extraArgs : new[] { "build", target }.Concat(extraArgs.Skip(1)).ToArray();

        var lines = new List<string>();
        var errors = new List<string>();
        int warningCount = 0;

        try
        {
            var psi = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = workspacePath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start 'dotnet build'.");

            using var reg = cancellationToken.Register(() =>
            {
                try { if (!proc.HasExited) proc.Kill(entireProcessTree: true); } catch { }
            });

            void HandleLine(string? data)
            {
                if (data is null) return;
                lock (lines) lines.Add(data);
                if (ErrorLineRegex.IsMatch(data))
                {
                    lock (errors) errors.Add(data.Trim());
                }
                else if (WarningLineRegex.IsMatch(data))
                {
                    Interlocked.Increment(ref warningCount);
                }
                onOutput?.Invoke(data);
            }

            proc.OutputDataReceived += (_, e) => HandleLine(e.Data);
            proc.ErrorDataReceived += (_, e) => HandleLine(e.Data);

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            await proc.WaitForExitAsync(cancellationToken);

            var uniqueErrors = errors.Distinct(StringComparer.Ordinal).ToList();
            return new SolutionBuildResult(
                Success: proc.ExitCode == 0,
                ExitCode: proc.ExitCode,
                ErrorCount: uniqueErrors.Count > 0 ? uniqueErrors.Count : (proc.ExitCode == 0 ? 0 : 1),
                WarningCount: warningCount,
                Errors: uniqueErrors,
                RawOutput: string.Join(Environment.NewLine, lines));
        }
        catch (Exception ex)
        {
            onOutput?.Invoke($"Error: {ex.Message}");
            return new SolutionBuildResult(false, -1, 1, 0, [ex.Message], ex.Message);
        }
    }

    private static string? FindBuildTarget(string workspacePath)
    {
        var slnx = Directory.GetFiles(workspacePath, "*.slnx", SearchOption.TopDirectoryOnly).FirstOrDefault();
        if (!string.IsNullOrEmpty(slnx)) return slnx;

        var sln = Directory.GetFiles(workspacePath, "*.sln", SearchOption.TopDirectoryOnly).FirstOrDefault();
        return sln;
    }
}
