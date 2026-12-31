namespace ArchStudio.Services;

public record WorkspaceFileEntry(
    string Name,
    string RelativePath,
    string FullPath,
    bool IsDirectory,
    string Extension);

public class WorkspaceFileService
{
    private static readonly HashSet<string> IgnoredDirectories = new(StringComparer.OrdinalIgnoreCase)
    {
        "bin", "obj", ".git", ".vs", "node_modules", "TestResults", ".idea", "publish", "Releases"
    };

    private static readonly HashSet<string> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".dll", ".exe", ".pdb", ".png", ".jpg", ".jpeg", ".gif", ".ico", ".webp",
        ".zip", ".nupkg", ".snupkg", ".ttf", ".woff", ".woff2", ".pdf", ".db", ".sqlite"
    };

    public bool IsBinaryFile(string path)
        => BinaryExtensions.Contains(Path.GetExtension(path));

    public List<WorkspaceFileEntry> GetChildren(string workspacePath, string? relativeDir = null)
    {
        if (string.IsNullOrWhiteSpace(workspacePath) || !Directory.Exists(workspacePath))
            return new();

        var fullDir = string.IsNullOrEmpty(relativeDir)
            ? workspacePath
            : ResolveSafePath(workspacePath, relativeDir);

        if (fullDir == null || !Directory.Exists(fullDir))
            return new();

        var results = new List<WorkspaceFileEntry>();

        foreach (var dir in Directory.GetDirectories(fullDir).OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(dir);
            if (IgnoredDirectories.Contains(name)) continue;
            var rel = Path.GetRelativePath(workspacePath, dir).Replace('\\', '/');
            results.Add(new WorkspaceFileEntry(name, rel, dir, true, string.Empty));
        }

        foreach (var file in Directory.GetFiles(fullDir).OrderBy(f => Path.GetFileName(f), StringComparer.OrdinalIgnoreCase))
        {
            var name = Path.GetFileName(file);
            var ext = Path.GetExtension(file).ToLowerInvariant();
            if (BinaryExtensions.Contains(ext)) continue;
            var rel = Path.GetRelativePath(workspacePath, file).Replace('\\', '/');
            results.Add(new WorkspaceFileEntry(name, rel, file, false, ext));
        }

        return results;
    }

    public async Task<string> ReadFileAsync(string workspacePath, string relativePath)
    {
        var full = ResolveSafePath(workspacePath, relativePath)
            ?? throw new UnauthorizedAccessException("Path escapes workspace root.");

        if (!File.Exists(full))
            throw new FileNotFoundException($"File not found: {relativePath}");

        var info = new FileInfo(full);
        if (info.Length > 2 * 1024 * 1024)
            throw new InvalidOperationException("File is larger than 2 MB and cannot be opened in the inline editor.");

        return await File.ReadAllTextAsync(full);
    }

    public async Task WriteFileAsync(string workspacePath, string relativePath, string content)
    {
        var full = ResolveSafePath(workspacePath, relativePath)
            ?? throw new UnauthorizedAccessException("Path escapes workspace root.");

        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        await File.WriteAllTextAsync(full, content);
    }

    public async Task CreateFileAsync(string workspacePath, string relativePath)
    {
        var full = ResolveSafePath(workspacePath, relativePath)
            ?? throw new UnauthorizedAccessException("Path escapes workspace root.");

        if (File.Exists(full))
            throw new InvalidOperationException($"File already exists: {relativePath}");

        var dir = Path.GetDirectoryName(full);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        await File.WriteAllTextAsync(full, string.Empty);
    }

    public void DeleteFile(string workspacePath, string relativePath)
    {
        var full = ResolveSafePath(workspacePath, relativePath)
            ?? throw new UnauthorizedAccessException("Path escapes workspace root.");

        if (File.Exists(full))
            File.Delete(full);
    }

    public string NormalizeToRelativePath(string workspacePath, string pathOrRelative)
    {
        if (Path.IsPathRooted(pathOrRelative))
            return Path.GetRelativePath(workspacePath, pathOrRelative).Replace('\\', '/');
        return pathOrRelative.Replace('\\', '/');
    }

    public string? ResolveSafePath(string workspacePath, string relativePath)
    {
        try
        {
            var root = Path.GetFullPath(workspacePath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                       + Path.DirectorySeparatorChar;
            var candidate = Path.GetFullPath(Path.Combine(workspacePath, relativePath.Replace('/', Path.DirectorySeparatorChar)));
            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase) ? candidate : null;
        }
        catch
        {
            return null;
        }
    }
}
