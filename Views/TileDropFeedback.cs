using System.Windows;

namespace DockPad.Views;

/// <summary>État temporaire d'un survol de dépôt ; ne modifie ni la cellule ni sa tuile.</summary>
public static class TileDropFeedback
{
    public static readonly DependencyProperty LabelProperty = DependencyProperty.RegisterAttached(
        "Label", typeof(string), typeof(TileDropFeedback), new PropertyMetadata(""));
    public static string GetLabel(DependencyObject target) => (string)target.GetValue(LabelProperty);
    public static void SetLabel(DependencyObject target, string value) => target.SetValue(LabelProperty, value);
}
