using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media.Animation;
using DockPad.Models;
using DockPad.Services;

namespace DockPad.Views;

public partial class DiscoveryPanel : UserControl
{
    public event Action<string>? ShowRequested;
    public Func<string, string>? Explain { get; set; }
    public DiscoveryPanel() => InitializeComponent();
    public void Refresh(DiscoveryProgress state, IReadOnlyList<string> visible, string? justCompleted = null)
    {
        var count = state.Count(visible);
        CountLabel.Text = Loc.F("Discovery_Count", count, visible.Count);
        Progress.Maximum = visible.Count; Progress.Value = count;
        Completion.Visibility = count == visible.Count ? Visibility.Visible : Visibility.Collapsed;
        var current = visible.FirstOrDefault(id => !state.Completed.Contains(id));
        Steps.Children.Clear();
        foreach (var id in visible)
        {
            var done = state.Completed.Contains(id);
            var row = new DockPanel { MinHeight = 34, LastChildFill = true };
            var check = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), SnapsToDevicePixels = true, UseLayoutRounding = true };
            check.SetResourceReference(BorderBrushProperty, done ? "Brush.CreationWeb" : "Brush.BorderStrong");
            if (done)
            {
                check.SetResourceReference(BackgroundProperty, "Brush.CreationWeb");
                check.Child = new DockPad.Controls.FaIcon { Kind = DockPad.Controls.FaKind.Check, FontSize = 12 };
                ((FrameworkElement)check.Child).SetResourceReference(TextBlock.ForegroundProperty, "Brush.OnAccent");
            }
            if (id == current)
            {
                var button = new Button { Content = Loc.T("Discovery_Show"), Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(6, 3, 6, 3), FontSize = 11, VerticalAlignment = VerticalAlignment.Center };
                button.SetResourceReference(ForegroundProperty, "Brush.AccentText");
                button.Click += (_, _) => ShowRequested?.Invoke(id);
                DockPanel.SetDock(button, Dock.Right); row.Children.Add(button);
            }
            var label = new TextBlock { Text = StepLabel(id), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 4, 4) };
            label.SetResourceReference(TextBlock.ForegroundProperty, done ? "Brush.TextSubtle" : "Brush.Text");
            if (done) label.TextDecorations = TextDecorations.Strikethrough;
            var toggle = new ToggleButton
            {
                IsChecked = done, Style = (Style)FindResource("DiscoveryStepToggle"),
                Content = new DockPanel { Children = { check, label } },
                ToolTip = Loc.T(done ? "Discovery_MarkTodo" : "Discovery_MarkDone"),
            };
            AutomationProperties.SetName(toggle, StepLabel(id));
            toggle.Click += (_, _) => DiscoveryService.SetCompleted(id, toggle.IsChecked == true);
            row.Children.Add(toggle);
            var content = new StackPanel { Children = { row } };
            if (id == current)
            {
                var help = new TextBlock { Text = Explain?.Invoke(id) ?? StepExplanation(id), TextWrapping = TextWrapping.Wrap,
                    FontSize = 12, Margin = new Thickness(26, 0, 4, 10) };
                help.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextLabel");
                content.Children.Add(help);
            }
            var border = new Border { Child = content, CornerRadius = new CornerRadius(4), Padding = new Thickness(8, 0, 8, 0), SnapsToDevicePixels = true, UseLayoutRounding = true };
            if (id == current) border.SetResourceReference(BackgroundProperty, "Brush.AccentSoft");
            Steps.Children.Add(border);
            if (id == justCompleted && SystemParameters.ClientAreaAnimation)
                check.BeginAnimation(OpacityProperty, new DoubleAnimation(0.2, 1, TimeSpan.FromMilliseconds(250)));
        }
        var index = visible.ToList().IndexOf(current ?? "");
        StepsScroll.ScrollToVerticalOffset(Math.Max(0, index * 34 - 110));
    }
    public static string StepLabel(string id) => Loc.T(id switch
    {
        "O1" => "Discovery_O1", "O2" => "Discovery_O2", "O3" => "Discovery_O3", "O4" => "Discovery_O4",
        "O5" => "Discovery_O5", "O6" => "Discovery_O6", "O7" => "Discovery_O7", "O8" => "Discovery_O8",
        "O9" => "Discovery_O9", "O10" => "Discovery_O10", "O11" => "Discovery_O11", _ => "Discovery_O12",
    });
    public static string StepExplanation(string id, string hotkey = "", string first = "Ctrl", string second = "Shift") => id switch
    {
        "O1" => Loc.F("Discovery_O1_Help", hotkey),
        "O2" => Loc.T("Discovery_O2_Help"), "O3" => Loc.T("Discovery_O3_Help"),
        "O4" => Loc.F("Discovery_O4_Help", first, second),
        "O5" => Loc.T("Discovery_O5_Help"), "O6" => Loc.T("Discovery_O6_Help"),
        "O7" => Loc.T("Discovery_O7_Help"), "O8" => Loc.T("Discovery_O8_Help"),
        "O9" => Loc.T("Discovery_O9_Help"), "O10" => Loc.T("Discovery_O10_Help"),
        "O11" => Loc.T("Discovery_O11_Help"), _ => Loc.T("Discovery_O12_Help"),
    };
    private void Collapse_Click(object sender, RoutedEventArgs e) => DiscoveryService.SetDisplay(true);
    private void Hide_Click(object sender, RoutedEventArgs e) => DiscoveryService.SetDisplay(true, true);
}
