using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using DockPad.Services;

namespace DockPad.Views;

/// <summary>Repère modal dans la fenêtre : la découpe laisse voir la vraie cible, sans la recopier.</summary>
internal sealed class DiscoveryGuide : Grid
{
    private readonly FrameworkElement _target;
    private readonly Canvas _canvas = new();
    private readonly Path _shade = new() { IsHitTestVisible = false };
    private readonly Border _outline = new() { BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(6),
        IsHitTestVisible = false, SnapsToDevicePixels = true, UseLayoutRounding = true };
    private readonly Border _bubble;
    private readonly FrameworkElement? _preview;
    internal Button Understood { get; }
    internal Button MarkDone { get; }
    internal FrameworkElement Target => _target;
    internal Rect TargetBounds { get; private set; }
    internal Rect BubbleBounds { get; private set; }

    internal DiscoveryGuide(FrameworkElement target, string title, string explanation, Action close, Action mark,
        FrameworkElement? preview = null)
    {
        _target = target; _preview = preview;
        Background = Brushes.Transparent;
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        KeyboardNavigation.SetControlTabNavigation(this, KeyboardNavigationMode.Cycle);
        AutomationProperties.SetName(this, title);
        AutomationProperties.SetHelpText(this, explanation);
        if (preview != null)
        {
            preview.IsHitTestVisible = false;
            KeyboardNavigation.SetTabNavigation(preview, KeyboardNavigationMode.None);
            _canvas.Children.Add(preview);
        }
        _shade.SetResourceReference(Shape.FillProperty, "Brush.DiscoveryScrim");
        _outline.SetResourceReference(Border.BorderBrushProperty, "Brush.Accent");
        _canvas.Children.Add(_shade); _canvas.Children.Add(_outline);
        var text = new TextBlock { Text = explanation, TextWrapping = TextWrapping.Wrap, FontSize = 13, Margin = new Thickness(0, 8, 0, 14) };
        text.SetResourceReference(TextBlock.ForegroundProperty, "Brush.TextLabel");
        AutomationProperties.SetLiveSetting(text, AutomationLiveSetting.Polite);
        var heading = new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
        heading.SetResourceReference(TextBlock.ForegroundProperty, "Brush.Text");
        Understood = MakeButton(Loc.T("Discovery_Understood"), "SecondaryButton");
        MarkDone = MakeButton(Loc.T("Discovery_MarkDone"), "PrimaryButton");
        Understood.Click += (_, _) => close(); MarkDone.Click += (_, _) => mark();
        var actions = new WrapPanel();
        actions.Children.Add(Understood); actions.Children.Add(MarkDone);
        _bubble = new Border { CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1), Padding = new Thickness(16),
            SnapsToDevicePixels = true, UseLayoutRounding = true,
            Child = new StackPanel { Children = { heading, text, actions } } };
        _bubble.SetResourceReference(Border.BackgroundProperty, "Brush.SurfaceCard");
        _bubble.SetResourceReference(Border.BorderBrushProperty, "Brush.BorderStrong");
        _canvas.Children.Add(_bubble); Children.Add(_canvas);
        SizeChanged += (_, _) => Position();
        PreviewMouseDown += (_, e) =>
        {
            if (BubbleBounds.Contains(e.GetPosition(this))) return;
            e.Handled = true; close();
        };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { e.Handled = true; close(); } };
        Loaded += (_, _) =>
        {
            Position(); Understood.Focus();
            if (SystemParameters.ClientAreaAnimation)
                _bubble.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));
        };
    }

    private Button MakeButton(string label, string style)
    {
        var button = new Button { Content = label, Style = (Style)FindResource(style), Padding = new Thickness(9, 6, 9, 6), Margin = new Thickness(0, 0, 6, 0) };
        AutomationProperties.SetName(button, label);
        return button;
    }

    internal void Position()
    {
        if (ActualWidth <= 0 || ActualHeight <= 0) return;
        if (_preview != null)
        {
            _preview.Measure(new Size(Math.Min(440, ActualWidth - 32), double.PositiveInfinity));
            Canvas.SetLeft(_preview, Math.Max(16, (ActualWidth - _preview.DesiredSize.Width) / 2));
            Canvas.SetTop(_preview, 80);
            _preview.Arrange(new Rect(new Point(Canvas.GetLeft(_preview), 80), _preview.DesiredSize));
        }
        var p = _target.TranslatePoint(new Point(), this);
        var bounds = new Rect(p, _target.RenderSize);
        bounds.Inflate(4, 4);
        bounds.Intersect(new Rect(2, 2, Math.Max(0, ActualWidth - 4), Math.Max(0, ActualHeight - 4)));
        if (bounds.IsEmpty) return;
        TargetBounds = bounds;
        _shade.Data = new CombinedGeometry(GeometryCombineMode.Exclude,
            new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)), new RectangleGeometry(bounds, 6, 6));
        Canvas.SetLeft(_outline, bounds.Left); Canvas.SetTop(_outline, bounds.Top);
        _outline.Width = bounds.Width; _outline.Height = bounds.Height;
        _bubble.Width = Math.Min(340, ActualWidth - 24);
        _bubble.Measure(new Size(_bubble.Width, double.PositiveInfinity));
        var size = _bubble.DesiredSize;
        double x, y;
        if (bounds.Right + 12 + size.Width <= ActualWidth - 12) { x = bounds.Right + 12; y = bounds.Top; }
        else if (bounds.Left - 12 - size.Width >= 12) { x = bounds.Left - 12 - size.Width; y = bounds.Top; }
        else { x = bounds.Left; y = bounds.Bottom + 12 + size.Height <= ActualHeight - 12 ? bounds.Bottom + 12 : bounds.Top - 12 - size.Height; }
        x = Math.Clamp(x, 12, Math.Max(12, ActualWidth - size.Width - 12));
        y = Math.Clamp(y, 12, Math.Max(12, ActualHeight - size.Height - 12));
        Canvas.SetLeft(_bubble, x); Canvas.SetTop(_bubble, y);
        BubbleBounds = new Rect(new Point(x, y), size);
    }
}
