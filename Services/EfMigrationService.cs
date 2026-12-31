using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ArchStudio.Services;

public record EfWorkspaceStatus(
    bool IsDotnetEfInstalled,
    string? DotnetEfVersion,
    bool HasPersistenceProject,
    bool HasIdentityProject,
    bool HasWebApiProject,
    bool NeedsRestore,
    List<string> ApplicationMigrations,
    List<string> IdentityMigrations);

public record EfCommandResult(bool Success, int ExitCode, string Output);

public class EfMigrationService
{
    private static readonly Regex ValidMigrationNameRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled);

    public bool IsValidMigrationName(string? name)
        => !string.IsNullOrWhiteSpace(name) && ValidMigrationNameRegex.IsMatch(name.Trim());

    public string GetProjectRelativePath(string rootNamespace, string contextName)
        => contextName == "IdentityDbContext"
            ? Path.Combine("src", "Infrastructure", $"{rootNamespace}.Infrastructure.Identity")
            : Path.Combine("src", "Infrastructure", $"{rootNamespace}.Infrastructure.Persistence");

    public string GetStartupRelativePath(string rootNamespace)
        => Path.Combine("src", "Presentation", $"{rootNamespace}.WebAPI");

    public async Task<EfWorkspaceStatus> InspectWorkspaceAsync(string workspacePath, string rootNamespace)
    {
        var (efInstalled, efVersion) = await CheckDotnetEfAsync();

        var persistenceDir = Path.Combine(workspacePath, "src", "Infrastructure", $"{rootNamespace}.Infrastructure.Persistence");
        var identityDir = Path.Combine(workspacePath, "src", "Infrastructure", $"{rootNamespace}.Infrastructure.Identity");
        var webApiDir = Path.Combine(workspacePath, "src", "Presentation", $"{rootNamespace}.WebAPI");

        var hasPersistence = Directory.Exists(persistenceDir);
        var hasIdentity = Directory.Exists(identityDir);
        var hasWebApi = Directory.Exists(webApiDir);

        var needsRestore =
            (hasPersistence && !File.Exists(Path.Combine(persistenceDir, "obj", "project.assets.json"))) ||
            (hasIdentity && !File.Exists(Path.Combine(identityDir, "obj", "project.assets.json"))) ||
            (hasWebApi && !File.Exists(Path.Combine(webApiDir, "obj", "project.assets.json")));

        return new EfWorkspaceStatus(
            IsDotnetEfInstalled: efInstalled,
            DotnetEfVersion: efVersion,
            HasPersistenceProject: hasPersistence,
            HasIdentityProject: hasIdentity,
            HasWebApiProject: hasWebApi,
            NeedsRestore: needsRestore,
            ApplicationMigrations: GetMigrationFiles(persistenceDir),
            IdentityMigrations: GetMigrationFiles(identityDir));
    }

    public Task<EfCommandResult> RestoreAsync(string workspacePath, Action<string>? onOutput = null)
        => RunDotnetAsync(workspacePath, ["restore"], onOutput);

    public Task<EfCommandResult> AddMigrationAsync(
        string workspacePath,
        string rootNamespace,
        string contextName,
        string migrationName,
        Action<string>? onOutput = null)
    {
        if (!IsValidMigrationName(migrationName))
            return Task.FromResult(new EfCommandResult(false, -1, "Invalid migration name. Use letters, digits, and underscores only."));

        var args = new[]
        {
            "ef", "migrations", "add", migrationName.Trim(),
            "--project", GetProjectRelativePath(rootNamespace, contextName),
            "--startup-project", GetStartupRelativePath(rootNamespace),
            "--context", contextName
        };

        return RunDotnetAsync(workspacePath, args, onOutput);
    }

    public Task<EfCommandResult> UpdateDatabaseAsync(
        string workspacePath,
        string rootNamespace,
        string contextName,
        Action<string>? onOutput = null)
    {
        var args = new[]
        {
            "ef", "database", "update",
            "--project", GetProjectRelativePath(rootNamespace, contextName),
            "--startup-project", GetStartupRelativePath(rootNamespace),
            "--context", contextName
        };

        return RunDotnetAsync(workspacePath, args, onOutput);
    }

    public string BuildCliPreview(string rootNamespace, string contextName, string action, string? migrationName = null)
    {
        var proj = GetProjectRelativePath(rootNamespace, contextName);
        var startup = GetStartupRelativePath(rootNamespace);

        if (action == "add")
        {
            var name = string.IsNullOrWhiteSpace(migrationName) ? "InitMigration" : migrationName.Trim();
            return $"dotnet ef migrations add {name} --project \"{proj}\" --startup-project \"{startup}\" --context {contextName}";
        }

        return $"dotnet ef database update --project \"{proj}\" --startup-project \"{startup}\" --context {contextName}";
    }

    private static List<string> GetMigrationFiles(string projectDir)
    {
        var migrationsDir = Path.Combine(projectDir, "Migrations");
        if (!Directory.Exists(migrationsDir))
            return new List<string>();

        return Directory.GetFiles(migrationsDir, "*.cs", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(n => n != null && !n.EndsWith(".Designer", StringComparison.OrdinalIgnoreCase) && !n.EndsWith("ModelSnapshot", StringComparison.OrdinalIgnoreCase))
            .Select(n => n!)
            .OrderBy(n => n)
            .ToList();
    }

    private static async Task<(bool installed, string? version)> CheckDotnetEfAsync()
    {
        try
        {
            var psi = new ProcessStartInfo("dotnet")
            {
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            psi.ArgumentList.Add("ef");
            psi.ArgumentList.Add("--version");

            using var proc = Process.Start(psi);
            if (proc is null) return (false, null);

            var stdout = await proc.StandardOutput.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (proc.ExitCode == 0)
            {
                var line = stdout.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).LastOrDefault()?.Trim();
                return (true, line);
            }

            return (false, null);
        }
        catch
        {
            return (false, null);
        }
    }

    private static async Task<EfCommandResult> RunDotnetAsync(string workingDirectory, string[] args, Action<string>? onOutput)
    {
        var lines = new List<string>();
        try
        {
            var psi = new ProcessStartInfo("dotnet")
            {
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            foreach (var arg in args)
                psi.ArgumentList.Add(arg);

            using var proc = Process.Start(psi)
                ?? throw new InvalidOperationException("Failed to start 'dotnet' process.");

            proc.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lines.Add(e.Data);
                    onOutput?.Invoke(e.Data);
                }
            };
            proc.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lines.Add(e.Data);
                    onOutput?.Invoke(e.Data);
                }
            };

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();
            await proc.WaitForExitAsync();

            return new EfCommandResult(proc.ExitCode == 0, proc.ExitCode, string.Join(Environment.NewLine, lines));
        }
        catch (Exception ex)
        {
            onOutput?.Invoke($"Error: {ex.Message}");
            return new EfCommandResult(false, -1, ex.Message);
        }
    }
}
