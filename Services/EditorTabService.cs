namespace ArchStudio.Services;

public class OpenFileTab
{
    public string RelativePath { get; init; } = string.Empty;
    public string FileName => Path.GetFileName(RelativePath);
    public string Extension => Path.GetExtension(RelativePath).ToLowerInvariant();
    public string Content { get; set; } = string.Empty;
    public string OriginalContent { get; set; } = string.Empty;
    public bool IsDirty => !string.Equals(Content, OriginalContent, StringComparison.Ordinal);
    public int? PendingLine { get; set; }
}

public class EditorTabService
{
    private readonly WorkspaceFileService _files;
    private readonly OutputBusService _outputBus;

    public List<OpenFileTab> OpenFiles { get; } = new();
    public string? ActiveFilePath { get; private set; } // null means Entity Designer tab is active

    public OpenFileTab? ActiveTab
        => ActiveFilePath == null
            ? null
            : OpenFiles.FirstOrDefault(t => string.Equals(t.RelativePath, ActiveFilePath, StringComparison.OrdinalIgnoreCase));

    public event Action? OnChanged;

    public EditorTabService(WorkspaceFileService files, OutputBusService outputBus)
    {
        _files = files;
        _outputBus = outputBus;
    }

    public void ActivateDesigner()
    {
        ActiveFilePath = null;
        OnChanged?.Invoke();
    }

    public void ActivateFile(string relativePath)
    {
        var norm = relativePath.Replace('\\', '/');
        if (OpenFiles.Any(t => string.Equals(t.RelativePath, norm, StringComparison.OrdinalIgnoreCase)))
        {
            ActiveFilePath = norm;
            OnChanged?.Invoke();
        }
    }

    public async Task OpenFileAsync(string workspacePath, string pathOrRelative, int? lineNumber = null)
    {
        if (string.IsNullOrWhiteSpace(workspacePath) || string.IsNullOrWhiteSpace(pathOrRelative))
            return;

        var rel = _files.NormalizeToRelativePath(workspacePath, pathOrRelative);
        var existing = OpenFiles.FirstOrDefault(t => string.Equals(t.RelativePath, rel, StringComparison.OrdinalIgnoreCase));
        if (existing != null)
        {
            existing.PendingLine = lineNumber;
            ActiveFilePath = existing.RelativePath;
            OnChanged?.Invoke();
            return;
        }

        try
        {
            var content = await _files.ReadFileAsync(workspacePath, rel);
            var tab = new OpenFileTab
            {
                RelativePath = rel,
                Content = content,
                OriginalContent = content,
                PendingLine = lineNumber
            };
            OpenFiles.Add(tab);
            ActiveFilePath = tab.RelativePath;
            OnChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _outputBus.Log(OutputChannel.Output, $"✗ Cannot open '{rel}': {ex.Message}", OutputLevel.Error);
            _outputBus.SetActiveChannel(OutputChannel.Output, true);
        }
    }

    public void UpdateContent(string relativePath, string newContent)
    {
        var tab = OpenFiles.FirstOrDefault(t => string.Equals(t.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
        if (tab == null) return;
        tab.Content = newContent;
        OnChanged?.Invoke();
    }

    public async Task<bool> SaveTabAsync(string workspacePath, string relativePath)
    {
        var tab = OpenFiles.FirstOrDefault(t => string.Equals(t.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
        if (tab == null) return false;

        try
        {
            await _files.WriteFileAsync(workspacePath, tab.RelativePath, tab.Content);
            tab.OriginalContent = tab.Content;
            _outputBus.Log(OutputChannel.Output, $"💾 Saved {tab.RelativePath}", OutputLevel.Success, tab.RelativePath);
            OnChanged?.Invoke();
            return true;
        }
        catch (Exception ex)
        {
            _outputBus.Log(OutputChannel.Output, $"✗ Failed to save '{tab.RelativePath}': {ex.Message}", OutputLevel.Error);
            return false;
        }
    }

    public void CloseTab(string relativePath)
    {
        var idx = OpenFiles.FindIndex(t => string.Equals(t.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
        if (idx < 0) return;

        var wasActive = string.Equals(ActiveFilePath, OpenFiles[idx].RelativePath, StringComparison.OrdinalIgnoreCase);
        OpenFiles.RemoveAt(idx);

        if (wasActive)
        {
            if (OpenFiles.Count > 0)
                ActiveFilePath = OpenFiles[Math.Min(idx, OpenFiles.Count - 1)].RelativePath;
            else
                ActiveFilePath = null;
        }

        OnChanged?.Invoke();
    }

    public void CloseAll()
    {
        OpenFiles.Clear();
        ActiveFilePath = null;
        OnChanged?.Invoke();
    }

    public void ClearPendingLine(string relativePath)
    {
        var tab = OpenFiles.FirstOrDefault(t => string.Equals(t.RelativePath, relativePath, StringComparison.OrdinalIgnoreCase));
        if (tab != null) tab.PendingLine = null;
    }
}
