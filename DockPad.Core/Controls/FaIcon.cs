using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;

namespace DockPad.Controls;

/// <summary>Clés Font Awesome Free 6.7.2. Aucun code Unicode dans les vues.</summary>
public enum FaKind
{
    Copy = 0xf0c5,
    Shield = 0xf3ed,
    Image = 0xf03e,
    ArrowLeft = 0xf060,
    ArrowRight = 0xf061,
    Move = 0xf08e,

    Bars = 0xf0c9,
    Grid = 0xf009,
    Star = 0xf005,
    Lock = 0xf023,
    Check = 0xf00c,
    Minus = 0xf068,
    Download = 0xf019,
    ChevronDown = 0xf078,
    ChevronRight = 0xf054,
    Plus = 0x2b,
    ArrowUp = 0xf062,
    ArrowDown = 0xf063,
    Trash = 0xf2ed,
    Clipboard = 0xf328,
    Gear = 0xf013,
    Globe = 0xf0ac,
    Terminal = 0xf120,
    Plug = 0xf1e6,
    Chart = 0xe473,
    Key = 0xf084,
    Refresh = 0xf021,
    Restore = 0xf2ea,
    Pen = 0xf304,
    Save = 0xf0c7,
    Folder = 0xf07b,
    Close = 0xf00d,
    Ellipsis = 0xf141,
    Play = 0xf04b,
    Switch = 0xf362,
    Warning = 0xf071,
    Info = 0xf129,
    Eye = 0xf06e,
    Clock = 0xf017,
}

/// <summary>Icône décorative : le bouton conserve son nom accessible et son infobulle.</summary>
public sealed class FaIcon : TextBlock
{
    private static readonly DependencyProperty NeutralForegroundProperty = DependencyProperty.Register(
        "NeutralForeground", typeof(Brush), typeof(FaIcon),
        new PropertyMetadata(null, (sender, _) => sender.CoerceValue(ForegroundProperty)));

    static FaIcon()
    {
        ForegroundProperty.OverrideMetadata(typeof(FaIcon), new FrameworkPropertyMetadata(
            SystemColors.ControlTextBrush, FrameworkPropertyMetadataOptions.Inherits, null, SoftenNeutralForeground));
    }

    // Un Setter de Foreground sur FaIcon masquerait l'héritage des boutons : blanc sur accent,
    // sélection, danger et désactivation. Seule la couleur de texte neutre héritée est adoucie.
    // La ressource dynamique séparée invalide aussi la coercition lors d'une bascule de thème.
    private static object SoftenNeutralForeground(DependencyObject sender, object value)
    {
        var icon = (FaIcon)sender;
        var source = DependencyPropertyHelper.GetValueSource(icon, ForegroundProperty).BaseValueSource;
        if (source is BaseValueSource.Default or BaseValueSource.Inherited
            && (ReferenceEquals(value, SystemColors.ControlTextBrush) || ReferenceEquals(value, icon.TryFindResource("Brush.Text"))))
            return icon.GetValue(NeutralForegroundProperty) ?? value;
        return value;
    }

    public static readonly FontFamily SolidFont = new(new Uri("pack://application:,,,/DockPad.Core;component/Assets/FontAwesome/"), "./#Font Awesome 6 Free Solid");
    public static readonly FontFamily RegularFont = new(new Uri("pack://application:,,,/DockPad.Core;component/Assets/FontAwesome/"), "./#Font Awesome 6 Free Regular");
    public static readonly DependencyProperty KindProperty = DependencyProperty.Register(nameof(Kind), typeof(FaKind), typeof(FaIcon), new PropertyMetadata(FaKind.Plus, Changed));
    public static readonly DependencyProperty RegularProperty = DependencyProperty.Register(nameof(Regular), typeof(bool), typeof(FaIcon), new PropertyMetadata(false, Changed));
    public FaKind Kind { get => (FaKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    public bool Regular { get => (bool)GetValue(RegularProperty); set => SetValue(RegularProperty, value); }

    public FaIcon()
    {
        SetResourceReference(NeutralForegroundProperty, "Brush.Icon");
        FontSize = 13;
        FontWeight = FontWeights.Normal;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Center;
        Focusable = false;
        IsHitTestVisible = false;
        TextOptions.SetTextFormattingMode(this, TextFormattingMode.Display);
        UpdateGlyph();
    }
    protected override System.Windows.Automation.Peers.AutomationPeer OnCreateAutomationPeer() => new IconPeer(this);
    private sealed class IconPeer(FaIcon owner) : System.Windows.Automation.Peers.FrameworkElementAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(FaIcon);
        protected override System.Windows.Automation.Peers.AutomationControlType GetAutomationControlTypeCore() => System.Windows.Automation.Peers.AutomationControlType.Text;
        protected override bool IsControlElementCore() => false;
        protected override bool IsContentElementCore() => false;
    }

    private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs e) => ((FaIcon)sender).UpdateGlyph();
    private void UpdateGlyph()
    {
        Text = char.ConvertFromUtf32((int)Kind);
        FontFamily = Regular ? RegularFont : SolidFont;
    }
}

/// <summary>Une nouvelle icône par bouton ; dans un style partagé, utiliser un DataTemplate.</summary>
[MarkupExtensionReturnType(typeof(FaIcon))]
public sealed class FaExtension : MarkupExtension
{
    public FaKind Kind { get; set; }
    public FaExtension(FaKind kind) => Kind = kind;
    public override object ProvideValue(IServiceProvider serviceProvider) => new FaIcon { Kind = Kind };
}
