using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Pharmacy.Desktop.Controls;

public enum BadgeSeverity
{
    Neutral,
    Success,
    Warning,
    Danger,
    Info
}

public partial class StatusBadge : UserControl
{
    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(StatusBadge),
            new PropertyMetadata(string.Empty, OnVisualChanged));

    public static readonly DependencyProperty SeverityProperty =
        DependencyProperty.Register(nameof(Severity), typeof(BadgeSeverity), typeof(StatusBadge),
            new PropertyMetadata(BadgeSeverity.Neutral, OnVisualChanged));

    public StatusBadge()
    {
        InitializeComponent();
        UpdateVisual();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public BadgeSeverity Severity
    {
        get => (BadgeSeverity)GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is StatusBadge badge)
        {
            badge.UpdateVisual();
        }
    }

    private void UpdateVisual()
    {
        StatusText.Text = Text;

        var (bgKey, fgKey) = Severity switch
        {
            BadgeSeverity.Success => ("Brush.SuccessSoft", "Brush.Success"),
            BadgeSeverity.Warning => ("Brush.WarningSoft", "Brush.Warning"),
            BadgeSeverity.Danger => ("Brush.DangerSoft", "Brush.Danger"),
            BadgeSeverity.Info => ("Brush.InfoSoft", "Brush.Info"),
            _ => ("Brush.SurfaceAlt", "Brush.TextSecondary")
        };

        if (TryFindResource(bgKey) is Brush bg)
        {
            BadgeBorder.Background = bg;
        }

        if (TryFindResource(fgKey) is Brush fg)
        {
            StatusDot.Fill = fg;
            StatusText.Foreground = fg;
            BadgeBorder.BorderBrush = fg;
            BadgeBorder.BorderThickness = new Thickness(0.5);
        }
    }
}
