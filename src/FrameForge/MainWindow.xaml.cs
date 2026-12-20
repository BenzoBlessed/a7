using System.Windows;
using System.Windows.Controls;
using FrameForge.Models;
using FrameForge.Services;

namespace FrameForge;

public partial class MainWindow : Window
{
    private readonly SystemInfoService _systemInfo = new();
    private readonly OptimizationService _optimization = new();
    private readonly List<TweakItem> _tweaks =
    [
        new() { Id = "visual-effects", Title = "Reduce Windows visual effects", Description = "Uses the Windows visual-effects preference for the current user. May make the desktop feel more responsive; does not directly raise GPU game performance.", Impact = "Low risk · UI preference" },
        new() { Id = "transparency", Title = "Disable transparency effects", Description = "Turns off translucent surfaces in the Windows shell. Small desktop rendering change; negligible expected impact while gaming.", Impact = "Low risk · UI preference" },
        new() { Id = "gamedvr", Title = "Disable background Game DVR capture", Description = "Disables the per-user Game DVR capture setting. Keep it enabled if you use background clips or captures.", Impact = "Optional · capture feature" }
    ];

    public MainWindow()
    {
        InitializeComponent();
        LoadSystemInfo();
    }

    private void LoadSystemInfo()
    {
        try
        {
            var info = _systemInfo.GetSnapshot();
            CpuValue.Text = info.Cpu;
            CoreValue.Text = $"{info.LogicalProcessors} logical processors";
            RamValue.Text = $"{info.TotalRamGb:F1} GB";
            RamFreeValue.Text = $"{info.AvailableRamGb:F1} GB available";
            WindowsValue.Text = info.Windows;
        }
        catch
        {
            CpuValue.Text = "Unavailable";
            RamValue.Text = "Unavailable";
            WindowsValue.Text = "Windows";
        }
    }

    private void ShowPage(string title, string subtitle, string eyebrow, UIElement content)
    {
        PageTitle.Text = title;
        PageSubtitle.Text = subtitle;
        PageEyebrow.Text = eyebrow;
        ContentHost.Children.Clear();
        ContentHost.Children.Add(content);
    }

    private void Dashboard_Click(object sender, RoutedEventArgs e)
    {
        PageTitle.Text = "Your gaming setup";
        PageSubtitle.Text = "A clear view of your system. No fake FPS promises.";
        PageEyebrow.Text = "OVERVIEW";
        ContentHost.Children.Clear();
        ContentHost.Children.Add(DashboardPanel);
    }

    private void Tuning_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Safe, reversible settings", FontSize = 21, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,0,0,6) });
        panel.Children.Add(new TextBlock { Text = "Select only the changes you want. A backup is written before each registry value is changed.", Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,0,0,18) });

        var checks = new List<CheckBox>();
        foreach (var tweak in _tweaks)
        {
            var card = new Border
            {
                Background = (System.Windows.Media.Brush)FindResource("PanelBrush"),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(18),
                Margin = new Thickness(0,0,0,12)
            };
            var stack = new StackPanel();
            var check = new CheckBox { Content = tweak.Title, IsChecked = false, FontWeight = FontWeights.SemiBold, Tag = tweak.Id };
            checks.Add(check);
            stack.Children.Add(check);
            stack.Children.Add(new TextBlock { Text = tweak.Description, Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24,2,0,7) });
            stack.Children.Add(new TextBlock { Text = tweak.Impact, Foreground = (System.Windows.Media.Brush)FindResource("AccentBrush"), FontSize = 11, Margin = new Thickness(24,0,0,0) });
            card.Child = stack;
            panel.Children.Add(card);
        }

        var apply = new Button { Content = "Apply selected settings", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0,8,0,0), Background = (System.Windows.Media.Brush)FindResource("AccentBrush"), Foreground = System.Windows.Media.Brushes.Black };
        apply.Click += (_, _) =>
        {
            var selected = checks.Where(c => c.IsChecked == true).Select(c => (string)c.Tag).ToArray();
            if (selected.Length == 0) { MessageBox.Show("Select at least one setting.", "FrameForge"); return; }
            var confirm = MessageBox.Show("FrameForge will back up the current values before changing them. Continue?", "Confirm changes", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;
            try
            {
                var result = _optimization.ApplySelected(selected);
                MessageBox.Show($"Applied {result.Count} setting(s). Sign out or restart Windows if a change is not immediately visible.", "FrameForge", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not apply the settings: {ex.Message}", "FrameForge", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        };
        panel.Children.Add(apply);
        ShowPage("Windows tuning", "Transparent changes with a rollback path.", "OPTIMIZATION", new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
    }

    private void Hardware_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Hardware monitor", FontSize = 21, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "CPU and memory inventory is available on the dashboard. GPU temperature, clock speeds, power draw and per-core telemetry require a hardware sensor provider such as LibreHardwareMonitor; no sensor driver is bundled in this starter release.", Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,10,0,0) });
        ShowPage("Hardware", "Inventory first; sensor telemetry is an optional integration.", "SYSTEM", panel);
    }

    private void FreshInstall_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Fresh Windows setup", FontSize = 21, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "This release provides a safe starting point. Installer automation, restore-point creation and driver installation are intentionally not enabled yet. Use official vendor download pages and verify each installer.", Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,10,0,0) });
        ShowPage("Fresh install", "Useful setup tools without silently installing software.", "TOOLS", panel);
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock { Text = "Restore the latest backup", FontSize = 21, FontWeight = FontWeights.SemiBold });
        panel.Children.Add(new TextBlock { Text = "Restores the most recent FrameForge backup file. This is limited to the exact registry values FrameForge previously changed.", Foreground = (System.Windows.Media.Brush)FindResource("MutedBrush"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0,10,0,16) });
        var restore = new Button { Content = "Restore latest backup", HorizontalAlignment = HorizontalAlignment.Left };
        restore.Click += (_, _) =>
        {
            if (MessageBox.Show("Restore the previous values from the latest backup?", "Confirm rollback", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                var count = _optimization.RestoreLatest();
                MessageBox.Show(count == 0 ? "No backup was found." : $"Restored {count} value(s).", "FrameForge");
            }
            catch (Exception ex) { MessageBox.Show(ex.Message, "Rollback failed", MessageBoxButton.OK, MessageBoxImage.Error); }
        };
        panel.Children.Add(restore);
        ShowPage("Restore & logs", "Undo the latest FrameForge registry batch.", "RECOVERY", panel);
    }
}
