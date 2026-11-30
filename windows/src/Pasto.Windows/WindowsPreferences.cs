using System.Text.Json;
using Microsoft.Win32;

namespace Pasto.Windows;

internal sealed record WindowsPreferences
{
    public bool PlaySounds { get; init; }
    public bool PasteToActiveApp { get; init; } = true;
    public bool PlainText { get; init; }
    public int HistoryDays { get; init; }
    public bool ShowDuringCapture { get; init; } = true;
    public bool ShowLinkPreviews { get; init; } = true;
    public bool StackReversed { get; init; }
    public StackPlacement? StackPosition { get; init; }
    public bool CapturePaused { get; init; }
    public DateTimeOffset? CapturePauseUntil { get; init; }
    public double PanelHeight { get; init; } = PanelWindow.DefaultPanelHeight;
    public bool IgnoreTransientClipboard { get; init; } = true;
    public ShortcutPreferences Shortcuts { get; init; } = new();
    public bool IgnorePrivateClipboard { get; init; } = true;
    public string[] ExcludedApplications { get; init; } = [];

    internal bool IsCapturePaused(DateTimeOffset now) =>
        CapturePaused && (CapturePauseUntil is not { } deadline || now < deadline);

    internal static WindowsPreferences Read(string path, bool persistInitialDefaults = false)
    {
        if (!File.Exists(path))
        {
            var hasHistory = File.Exists(Path.Combine(Path.GetDirectoryName(path) ?? "", "history.db"));
            var defaults = new WindowsPreferences
            {
                PlaySounds = !hasHistory,
                HistoryDays = hasHistory ? 0 : HistoryRetention.DefaultDays
            };
            if (persistInitialDefaults) defaults.Save(path);
            return defaults;
        }
        using var stream = File.OpenRead(path);
        var preferences = JsonSerializer.Deserialize<WindowsPreferences>(stream) ?? new();
        return preferences with
        {
            Shortcuts = preferences.Shortcuts?.RestorePersisted() ?? new(),
            HistoryDays = HistoryRetention.Choices.Contains(preferences.HistoryDays) ? preferences.HistoryDays : 0,
            PanelHeight = double.IsFinite(preferences.PanelHeight)
                ? Math.Clamp(preferences.PanelHeight, PanelWindow.MinimumPanelHeight, PanelWindow.MaximumPanelHeight)
                : PanelWindow.DefaultPanelHeight,
            ExcludedApplications = (preferences.ExcludedApplications ?? []).Where(value =>
                value is not null && Path.IsPathFullyQualified(value)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }

    internal void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporary = path + ".tmp";
        try
        {
            using (var stream = File.Create(temporary))
            {
                JsonSerializer.Serialize(stream, this);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, path, overwrite: true);
        }
        finally { File.Delete(temporary); }
    }
}

internal static class LoginLaunch
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "Pasto.Windows";
    private static string Command => $"\"{Environment.ProcessPath}\"";

    internal static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return Matches(key);
    }

    internal static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(ValueName, Command);
        else if (Matches(key)) key.DeleteValue(ValueName, throwOnMissingValue: false);
    }

    private static bool Matches(RegistryKey? key) =>
        string.Equals(key?.GetValue(ValueName) as string, Command, StringComparison.OrdinalIgnoreCase);
}
