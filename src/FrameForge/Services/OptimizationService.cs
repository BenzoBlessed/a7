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
        var requested = ids.Distinct().ToArray();
        var changes = requested.Select(id => id switch
        {
            "visual-effects" => (Id: id, Path: ExplorerVisualEffects, Name: "VisualFXSetting", Value: 2),
            "transparency" => (Id: id, Path: ThemesPersonalize, Name: "EnableTransparency", Value: 0),
            "gamedvr" => (Id: id, Path: GameDvrPolicy, Name: "AppCaptureEnabled", Value: 0),
            _ => throw new ArgumentException($"Unknown setting: {id}")
        }).ToArray();

        var backups = new List<RegistryBackup>();
        foreach (var change in changes)
        {
            using var key = Registry.CurrentUser.CreateSubKey(change.Path, writable: true)
                ?? throw new InvalidOperationException($"Cannot open registry key: {change.Path}");
            var exists = key.GetValueNames().Contains(change.Name, StringComparer.OrdinalIgnoreCase);
            var old = exists ? key.GetValue(change.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) : null;
            var kind = exists ? key.GetValueKind(change.Name).ToString() : RegistryValueKind.DWord.ToString();
            backups.Add(new RegistryBackup(change.Path, change.Name, exists, old?.ToString(), kind));
        }

        // Write the complete batch backup before making the first change.
        var backupPath = Path.Combine(_backupDirectory, $"backup-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.json");
        File.WriteAllText(backupPath, JsonSerializer.Serialize(backups, new JsonSerializerOptions { WriteIndented = true }));

        foreach (var change in changes)
        {
            using var key = Registry.CurrentUser.CreateSubKey(change.Path, writable: true)
                ?? throw new InvalidOperationException($"Cannot open registry key: {change.Path}");
            key.SetValue(change.Name, change.Value, RegistryValueKind.DWord);
        }

        return requested;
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
            {
                key.DeleteValue(item.Name, throwOnMissingValue: false);
            }
            else
            {
                var kind = ParseKind(item.Kind);
                object value = kind switch
                {
                    RegistryValueKind.DWord => int.Parse(item.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    RegistryValueKind.QWord => long.Parse(item.Value ?? "0", System.Globalization.CultureInfo.InvariantCulture),
                    RegistryValueKind.Binary => Convert.FromBase64String(item.Value ?? ""),
                    RegistryValueKind.MultiString => (item.Value ?? "").Split('\n'),
                    _ => item.Value ?? ""
                };
                key.SetValue(item.Name, value, kind);
            }
            restored++;
        }

        File.Delete(file);
        return restored;
    }

    private static RegistryValueKind ParseKind(string value) =>
        Enum.TryParse<RegistryValueKind>(value, out var kind) ? kind : RegistryValueKind.String;

    private sealed record RegistryBackup(string SubKey, string Name, bool Existed, string? Value, string Kind);
}
