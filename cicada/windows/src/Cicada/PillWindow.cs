using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Cicada.App;

/// The minimised meeting: a small dark pill at the bottom of the screen (like a dictation notch).
/// Clicking it opens the full notes window again; the tick ends the meeting.
sealed class PillWindow : Window
{
    readonly Controller app;
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(90) };
    readonly double[] levels = new double[18];
    readonly List<Border> bars = [];
    readonly TextBlock clock = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, FontFamily = Palette.Font };
    readonly TextBlock ending = new() { FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(0xFF, 0xB4, 0xA8)), VerticalAlignment = VerticalAlignment.Center, FontFamily = Palette.Font };
    readonly StackPanel wave = new() { Orientation = Orientation.Horizontal, Height = 22, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) };
    readonly System.Windows.Shapes.Ellipse dot = new() { Width = 8, Height = 8, Fill = Palette.Rec, VerticalAlignment = VerticalAlignment.Center };
    int frame;

    public PillWindow(Controller app)
    {
        this.app = app;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight; FontFamily = Palette.Font; Title = "Meeto";
        System.Windows.Documents.Typography.SetNumeralAlignment(clock, FontNumeralAlignment.Tabular);
        SourceInitialized += (_, _) => { Native.MakeNonActivating(this); ApplyCaptureSetting(); };
        for (int i = 0; i < levels.Length; i++)
        {
            var bar = new Border { Width = 3, Height = 4, CornerRadius = new CornerRadius(1.5), Background = Brushes.White, Margin = new Thickness(i == 0 ? 0 : 2.5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            bars.Add(bar); wave.Children.Add(bar);
        }
        Content = Build();
        tick.Tick += (_, _) => Animate();
        IsVisibleChanged += (_, _) => { if (IsVisible) tick.Start(); else tick.Stop(); };
        SizeChanged += (_, _) => Place();
    }

    FrameworkElement Build()
    {
        var open = Round(AppIcon.Bot(22), Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF), "Open Meeto", app.ExpandFromPill);
        var done = Round(Ui.Icon(Icons.Check, 16, Palette.Night, stroke: 2.6), Colors.White, "End meeting and write the notes", app.EndFromPill);
        var time = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0), Children = { dot, clock } };
        clock.Margin = new Thickness(8, 0, 0, 0);
        var middle = new Grid { Children = { wave, ending } };
        ending.Margin = new Thickness(12, 0, 12, 0);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { open, time, middle, done } };
        var pill = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF5, 0x1E, 0x1F, 0x22)), CornerRadius = new CornerRadius(24), Height = 48,
            Padding = new Thickness(7), BorderBrush = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1),
            Child = row, Cursor = Cursors.Hand, Margin = new Thickness(16, 10, 16, 18),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, Opacity = 0.28, BlurRadius = 22, ShadowDepth = 6, Direction = 270 },
            ToolTip = "Meeto is recording · click to open",
        };
        pill.MouseLeftButtonUp += (_, e) => { if (!e.Handled) app.ExpandFromPill(); };
        System.Windows.Automation.AutomationProperties.SetName(pill, "Meeto is recording, click to open");
        return pill;
    }

    static Button Round(UIElement content, Color bg, string name, Action click)
    {
        var b = new Button { Content = content, Width = 34, Height = 34, Background = new SolidColorBrush(bg), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, ToolTip = name, Focusable = false };
        b.Template = Ui.Template(plain: false, radius: 17);
        b.Click += (_, e) => { e.Handled = true; click(); };
        Ui.AutomationName(b, name);
        return b;
    }

    public void ShowPill()
    {
        Refresh();
        if (!IsVisible) Show();
        Place();
    }

    void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Bottom - ActualHeight;
    }

    public void ApplyCaptureSetting() => Native.SetCaptureVisible(this, app.Settings.ShowInCapture);

    public void Refresh()
    {
        if (!app.Listen.Listening) { if (IsVisible) Hide(); return; }
        var p = app.Ending;
        ending.Visibility = p is null ? Visibility.Collapsed : Visibility.Visible;
        wave.Visibility = p is null ? Visibility.Visible : Visibility.Hidden;
        Animate();
    }

    void Animate()
    {
        var listen = app.Listen;
        if (!listen.Listening) return;
        frame++;
        var level = listen.Level <= 0 ? 0 : Math.Clamp((20 * Math.Log10(listen.Level) + 52) / 46, 0, 1);
        Array.Copy(levels, 1, levels, 0, levels.Length - 1);
        levels[^1] = Math.Max(level, levels[^2] * 0.62);
        for (int i = 0; i < bars.Count; i++)
        {
            var shape = 0.55 + 0.45 * Math.Sin(i * 0.9 + frame * 0.35);
            bars[i].Height = 4 + 18 * levels[i] * shape;
            bars[i].Opacity = 0.55 + 0.45 * levels[i];
        }
        dot.Opacity = frame / 6 % 2 == 0 ? 1 : 0.35;
        if (listen.SessionId is { } id && app.Store.Get(id) is { } s) clock.Text = Languages.Clock((DateTimeOffset.Now - s.StartedAt).TotalSeconds);
        if (app.Ending is { } e) ending.Text = $"Ending in {Controller.EndingLeft(e)} s";
    }
}
