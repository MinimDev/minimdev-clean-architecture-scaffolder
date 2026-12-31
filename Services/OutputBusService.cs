using System.Text.RegularExpressions;

namespace ArchStudio.Services;

public enum OutputChannel
{
    Output,
    Build,
    WebAPI,
    WebUI,
    Migrations
}

public enum OutputLevel
{
    Info,
    Success,
    Warning,
    Error
}

public record OutputLogLine(
    OutputChannel Channel,
    OutputLevel Level,
    string Text,
    DateTime Timestamp,
    string? RelativeFilePath = null,
    int? LineNumber = null);

public class OutputBusService
{
    private const int MaxLinesPerChannel = 500;
    private readonly object _lock = new();
    private readonly Dictionary<OutputChannel, List<OutputLogLine>> _channels = new()
    {
        [OutputChannel.Output] = new(),
        [OutputChannel.Build] = new(),
        [OutputChannel.Migrations] = new()
    };

    private static readonly HashSet<string> ReservedCoreEntities = new(StringComparer.OrdinalIgnoreCase)
    {
        "AppSetting",
        "AuditLog",
        "Notification",
        "ApplicationUser",
        "RefreshToken",
        "OutboxMessage"
    };

    private static readonly Regex BuildErrorFileRegex = new(
        @"^([A-Za-z]:\\[^:(]+|[^:(]+\.(?:cs|razor|csproj))\((\d+)(?:,\d+)?\):\s*(error|warning)\s+",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public OutputChannel ActiveChannel { get; private set; } = OutputChannel.Output;
    public bool IsDrawerOpen { get; private set; } = true;
    public int BuildErrorCount { get; private set; }
    public int BuildWarningCount { get; private set; }

    public event Action? OnChanged;

    public static bool IsReservedCoreEntity(string? entityName)
        => !string.IsNullOrWhiteSpace(entityName) && ReservedCoreEntities.Contains(entityName.Trim());

    public void SetActiveChannel(OutputChannel channel, bool openDrawer = true)
    {
        ActiveChannel = channel;
        if (openDrawer) IsDrawerOpen = true;
        NotifyChanged();
    }

    public void ToggleDrawer()
    {
        IsDrawerOpen = !IsDrawerOpen;
        NotifyChanged();
    }

    public void SetDrawerOpen(bool open)
    {
        if (IsDrawerOpen == open) return;
        IsDrawerOpen = open;
        NotifyChanged();
    }

    public void ResetBuildCounts()
    {
        BuildErrorCount = 0;
        BuildWarningCount = 0;
        NotifyChanged();
    }

    public void Log(OutputChannel channel, string text, OutputLevel level = OutputLevel.Info, string? filePath = null, int? lineNumber = null)
    {
        if (channel is OutputChannel.WebAPI or OutputChannel.WebUI) return;

        if (channel == OutputChannel.Build)
        {
            if (level == OutputLevel.Error) BuildErrorCount++;
            else if (level == OutputLevel.Warning) BuildWarningCount++;

            if (filePath == null)
            {
                var m = BuildErrorFileRegex.Match(text.Trim());
                if (m.Success)
                {
                    filePath = m.Groups[1].Value.Trim();
                    if (int.TryParse(m.Groups[2].Value, out var ln))
                        lineNumber = ln;
                }
            }
        }

        lock (_lock)
        {
            var list = _channels[channel];
            list.Add(new OutputLogLine(channel, level, text, DateTime.Now, filePath, lineNumber));
            if (list.Count > MaxLinesPerChannel)
                list.RemoveRange(0, list.Count - MaxLinesPerChannel);
        }

        NotifyChanged();
    }

    public IReadOnlyList<OutputLogLine> GetLines(OutputChannel channel)
    {
        lock (_lock)
        {
            return _channels.TryGetValue(channel, out var list) ? list.ToList() : Array.Empty<OutputLogLine>();
        }
    }

    public void Clear(OutputChannel channel)
    {
        if (channel == OutputChannel.Build)
        {
            BuildErrorCount = 0;
            BuildWarningCount = 0;
        }

        lock (_lock)
        {
            if (_channels.TryGetValue(channel, out var list))
                list.Clear();
        }
        NotifyChanged();
    }

    private void NotifyChanged() => OnChanged?.Invoke();
}
