using System.Text.Json;
using Microsoft.Win32;

namespace FrameForge.Services;

/// <summary>
/// Applies a small allow-list of reversible, per-user settings.
/// No service disabling, kernel timer changes, or system-wide policy edits are performed.
/// </summary>
public sealed class OptimizationService
{
    private readonly string _backupDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "FrameForge", "backups");

    private const string ExplorerVisualEffects = @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects";
    private const string ThemesPersonalize = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    private const string GameDvrPolicy = @"Software\Microsoft\Windows\CurrentVersion\GameDVR";

    public OptimizationService() => Directory.CreateDirectory(_backupDirectory);

    public IReadOnlyList<string> ApplySelected(IEnumerable<string> ids)
    {
        var changed = new List<string>();
        foreach (var id in ids.Distinct())
        {
            switch (id)
            {
                case "visual-effects":
                    SetValue(ExplorerVisualEffects, "VisualFXSetting", 2, RegistryValueKind.DWord, id);
                    changed.Add(id);
                    break;
                case "transparency":
                    SetValue(ThemesPersonalize, "EnableTransparency", 0, RegistryValueKind.DWord, id);
                    changed.Add(id);
                    break;
                case "gamedvr":
                    SetValue(GameDvrPolicy, "AppCaptureEnabled", 0, RegistryValueKind.DWord, id);
                    changed.Add(id);
                    break;
            }
        }
        return changed;
    }

    public int RestoreLatest()
    {
        var file = Directory.GetFiles(_backupDirectory, "backup-*.json")
            .OrderByDescending(File.GetCreationTimeUtc).FirstOrDefault();
        if (file is null) return 0;

        var entries = JsonSerializer.Deserialize<List<RegistryBackup>>(File.ReadAllText(file)) ?? [];
        var restored = 0;
        foreach (var item in entries.AsEnumerable().Reverse())
        {
            using var key = Registry.CurrentUser.CreateSubKey(item.SubKey, writable: true);
            if (key is null) continue;
            if (!item.Existed)
                key.DeleteValue(item.Name, throwOnMissingValue: false);
            else
                key.SetValue(item.Name, item.Value!, ParseKind(item.Kind));
            restored++;
        }
        File.Delete(file);
        return restored;
    }

    private void SetValue(string subKey, string name, object value, RegistryValueKind kind, string tweakId)
    {
        using var key = Registry.CurrentUser.CreateSubKey(subKey, writable: true)
            ?? throw new InvalidOperationException($"Cannot open registry key: {subKey}");

        var existed = key.GetValueNames().Contains(name, StringComparer.OrdinalIgnoreCase);
        var oldValue = existed ? key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) : null;
        var oldKind = existed ? key.GetValueKind(name).ToString() : RegistryValueKind.String.ToString();

        var entry = new RegistryBackup(subKey, name, existed, oldValue, oldKind, tweakId);
        var path = Path.Combine(_backupDirectory, $"backup-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new[] { entry }, new JsonSerializerOptions { WriteIndented = true }));
        key.SetValue(name, value, kind);
    }

    private static RegistryValueKind ParseKind(string value) =>
        Enum.TryParse<RegistryValueKind>(value, out var kind) ? kind : RegistryValueKind.String;

    private sealed record RegistryBackup(
        string SubKey, string Name, bool Existed, object? Value, string Kind, string TweakId);
}
