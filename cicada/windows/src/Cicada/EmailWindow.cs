using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Cicada.App;

/// The email draft: written by the on-device model from a dictation or from a meeting's notes,
/// edited here, then opened in Gmail, Outlook or WhatsApp with everything filled in.
sealed class EmailWindow : Window
{
    readonly Controller app;
    readonly ContentControl body = new();
    readonly TextBox to = new(), subject = new(), message = new();
    readonly DispatcherTimer dots = new() { Interval = TimeSpan.FromMilliseconds(420) };
    readonly TextBlock dotsText = Ui.Text("", 15, Palette.Brand, FontWeights.SemiBold, wrap: false);
    readonly TextBlock statusChip = Ui.Text("", 12, Palette.AccentText, FontWeights.SemiBold, wrap: false);
    readonly Border statusBox = new() { CornerRadius = new CornerRadius(11), Padding = new Thickness(10, 3, 10, 4), VerticalAlignment = VerticalAlignment.Center };
    string? said;
    int tick;
    public Action? Retry { get; set; }

    public EmailWindow(Controller app)
    {
        this.app = app;
        Title = "New email · Meeto";
        Width = 640; Height = Math.Min(720, SystemParameters.WorkArea.Height - 40); MinWidth = 480; MinHeight = 480;
        Background = Palette.Page; FontFamily = Palette.Font; Icon = AppIcon.Image;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        statusBox.Child = statusChip;
        var title = Ui.Row(12, AppIcon.Bot(30), Ui.Heading("New email", 19), statusBox);
        title.Margin = new Thickness(28, 18, 0, 14);
        var dock = new DockPanel();
        DockPanel.SetDock(title, Dock.Top);
        dock.Children.Add(title);
        dock.Children.Add(body);
        Content = Ui.Frameless(this, dock);
        dots.Tick += (_, _) => { tick++; dotsText.Text = new string('•', tick % 3 + 1); };
        Closed += (_, _) => dots.Stop();
        foreach (var box in new[] { to, subject }) Ui.StyleField(box);
        message.AcceptsReturn = true; message.TextWrapping = TextWrapping.Wrap; message.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        message.FontSize = 14.5; message.FontFamily = Palette.Font; message.BorderThickness = new Thickness(0); message.Background = Brushes.Transparent;
        message.Padding = new Thickness(0); message.FocusVisualStyle = null;
        message.Template = new ControlTemplate(typeof(TextBox)) { VisualTree = new FrameworkElementFactory(typeof(ScrollViewer), "PART_ContentHost") };
        TextBlock.SetLineHeight(message, 22);
    }

    void Status(string text, bool ready)
    {
        statusChip.Text = text;
        statusChip.Foreground = ready ? Palette.Success : Palette.AccentText;
        statusBox.Background = ready ? Palette.SuccessPale : Palette.AccentPale;
    }

    static void Detach(FrameworkElement e)
    {
        switch (e.Parent)
        {
            case Panel p: p.Children.Remove(e); break;
            case Decorator d: d.Child = null; break;
            case ContentControl c: c.Content = null; break;
        }
    }

    public void Working(string what, string? dictation = null)
    {
        said = dictation ?? said;
        Status("Working on it", false);
        dots.Start();
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 460, Margin = new Thickness(24, 0, 24, 60) };
        var bot = AppIcon.Bot(72); bot.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(bot);
        Detach(dotsText);
        var row = Ui.Row(8, Ui.Text(what, 17, Palette.Ink, FontWeights.SemiBold, wrap: false), dotsText);
        row.HorizontalAlignment = HorizontalAlignment.Center; row.Margin = new Thickness(0, 18, 0, 6);
        stack.Children.Add(row);
        var hint = Ui.Text("Everything runs on this computer, so it can take a moment.", 13, Palette.Secondary);
        hint.TextAlignment = TextAlignment.Center;
        stack.Children.Add(hint);
        if (said is { Length: > 0 } s) stack.Children.Add(Said(s, 18));
        body.Content = stack;
    }

    public void Failed(string why)
    {
        dots.Stop();
        Status("Didn't work", false);
        var stack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxWidth = 460, Margin = new Thickness(24, 0, 24, 60) };
        var t = Ui.Heading("Couldn't write the email", 18); t.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(t);
        var w = Ui.Text(why, 13.5, Palette.Secondary); w.TextAlignment = TextAlignment.Center; w.Margin = new Thickness(0, 8, 0, 18);
        stack.Children.Add(w);
        var buttons = Ui.Row(8, Ui.Button("Close", Close, height: 40));
        if (Retry is { } again) buttons.Children.Add(Gap(Ui.Button("Try again", again, Ui.Kind.Primary, height: 40)));
        buttons.HorizontalAlignment = HorizontalAlignment.Center;
        stack.Children.Add(buttons);
        if (said is { Length: > 0 } s) stack.Children.Add(Said(s, 22));
        body.Content = stack;
    }

    public void Show(EmailDraft draft, string toEmails, IReadOnlyList<string> missing)
    {
        dots.Stop();
        Status("Ready to send", true);
        Detach(to); Detach(subject); Detach(message);
        to.Text = toEmails; subject.Text = draft.Subject; message.Text = draft.Body;
        var page = new StackPanel { Margin = new Thickness(28, 0, 28, 0) };
        page.Children.Add(Field("To", to, "Email addresses, separated by commas"));
        if (missing.Count > 0)
        {
            var hint = new WrapPanel { Margin = new Thickness(2, 8, 0, 0) };
            hint.Children.Add(Ui.Text("For " + string.Join(", ", missing) + " · ", 12, Palette.Secondary, wrap: false));
            foreach (var name in missing)
            {
                var add = Ui.LinkText($"add {WhoDoesWhat.FirstName(name)}'s email", () => { PeopleView.EditContact(app, name); FillMissing(name); }, 12);
                add.Margin = new Thickness(0, 0, 10, 0);
                hint.Children.Add(add);
            }
            page.Children.Add(hint);
        }
        page.Children.Add(Gap(Field("Subject", subject, null), 12, top: true));
        var card = new Border
        {
            Background = Palette.Surface, BorderBrush = Palette.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18),
            Padding = new Thickness(18, 14, 18, 14), Margin = new Thickness(0, 12, 0, 0), Child = message,
        };
        message.GotKeyboardFocus += (_, _) => card.BorderBrush = Palette.Brand;
        message.LostKeyboardFocus += (_, _) => card.BorderBrush = Palette.Line;
        Button? copy = null;
        copy = PeopleView.Small("Copy", Icons.Copy, () => PeopleView.Copy(copy!, (subject.Text.Length > 0 ? subject.Text + "\n\n" : "") + message.Text));
        var wa = PeopleView.Small("WhatsApp", Icons.Chat, () => Controller.Open(Share.WhatsApp(message.Text)));
        var outlook = PeopleView.Small("Outlook", Icons.Mail, () => Controller.Open(Share.Outlook(to.Text, subject.Text, message.Text)));
        var gmail = Ui.Button("Open in Gmail", () => Controller.Open(Share.Gmail(to.Text, subject.Text, message.Text)), Ui.Kind.Primary, Icons.Send, 40);
        gmail.MinWidth = 0; gmail.Padding = new Thickness(18, 0, 20, 0);
        var left = Ui.Row(8, copy, wa);
        var right = Ui.Row(8, outlook, gmail);
        var bar = new DockPanel { Margin = new Thickness(28, 12, 28, 18), LastChildFill = false };
        DockPanel.SetDock(left, Dock.Left); DockPanel.SetDock(right, Dock.Right);
        bar.Children.Add(left); bar.Children.Add(right);
        var grid = new Grid();
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition());
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(page, 0);
        var messageHost = new Border { Margin = new Thickness(28, 0, 28, 0), Child = card };
        Grid.SetRow(messageHost, 1);
        grid.Children.Add(page); grid.Children.Add(messageHost);
        if (said is { Length: > 0 } s)
        {
            var heard = Said(s, 10);
            heard.Margin = new Thickness(28, 10, 28, 0);
            Grid.SetRow(heard, 2);
            grid.Children.Add(heard);
        }
        Grid.SetRow(bar, 3);
        grid.Children.Add(bar);
        body.Content = grid;
        Dispatcher.BeginInvoke(() => { message.Focus(); message.CaretIndex = 0; }, DispatcherPriority.Loaded);
    }

    void FillMissing(string name)
    {
        if (WhoDoesWhat.Find(app.Settings.Contacts, name)?.Email is not { Length: > 0 } email) return;
        var list = to.Text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        if (!list.Contains(email, StringComparer.OrdinalIgnoreCase)) list.Add(email);
        to.Text = string.Join(", ", list);
    }

    static FrameworkElement Field(string label, TextBox box, string? placeholder)
    {
        var name = Ui.Text(label, 12.5, Palette.Secondary, FontWeights.SemiBold, wrap: false);
        name.Width = 64; name.VerticalAlignment = VerticalAlignment.Center;
        var hint = Ui.Text(placeholder ?? "", 13.5, Palette.Tertiary, wrap: false);
        hint.IsHitTestVisible = false; hint.VerticalAlignment = VerticalAlignment.Center;
        void Paint() => hint.Visibility = box.Text.Length == 0 && placeholder is not null ? Visibility.Visible : Visibility.Collapsed;
        box.TextChanged += (_, _) => Paint();
        Paint();
        var inner = new Grid { Children = { box, hint } };
        var dock = new DockPanel();
        DockPanel.SetDock(name, Dock.Left);
        dock.Children.Add(name); dock.Children.Add(inner);
        var frame = Ui.FieldFrame(dock, box);
        frame.Height = 44; frame.CornerRadius = new CornerRadius(14); frame.Padding = new Thickness(16, 0, 14, 0);
        return frame;
    }

    static FrameworkElement Said(string text, double top)
    {
        var label = Ui.Text("What you said", 12, Palette.Tertiary, FontWeights.SemiBold, wrap: false);
        var words = Ui.Text("“" + text.Trim() + "”", 12.5, Palette.Secondary);
        words.MaxHeight = 64; words.TextTrimming = TextTrimming.WordEllipsis;
        return new Border { Background = Palette.Subtle, CornerRadius = new CornerRadius(14), Padding = new Thickness(14, 10, 14, 10), Margin = new Thickness(0, top, 0, 0), Child = Ui.Stack(4, label, words) };
    }

    static T Gap<T>(T e, double size = 8, bool top = false) where T : FrameworkElement { e.Margin = top ? new Thickness(0, size, 0, 0) : new Thickness(size, 0, 0, 0); return e; }
}

/// The dictation pill: like the meeting pill, but for a short voice note that becomes an email.
sealed class DictationPill : Window
{
    readonly Controller app;
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(80) };
    readonly double[] levels = new double[22];
    readonly List<Border> bars = [];
    readonly TextBlock time = new() { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center, FontFamily = Palette.Font, Margin = new Thickness(0, 0, 12, 0) };
    DeviceRecorder? recorder;
    DateTime started;
    int frame;

    public DictationPill(Controller app)
    {
        this.app = app;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight; FontFamily = Palette.Font; Title = "Meeto · email by voice";
        System.Windows.Documents.Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular);
        SourceInitialized += (_, _) => Native.MakeNonActivating(this);
        var wave = new StackPanel { Orientation = Orientation.Horizontal, Height = 22, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 12, 0) };
        for (int i = 0; i < levels.Length; i++)
        {
            var bar = new Border { Width = 3, Height = 4, CornerRadius = new CornerRadius(1.5), Background = Brushes.White, Margin = new Thickness(i == 0 ? 0 : 2.5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            bars.Add(bar); wave.Children.Add(bar);
        }
        var cancel = Round(Ui.Icon(Icons.Close, 14, Brushes.White, stroke: 2.2), Color.FromArgb(0x2E, 0xFF, 0xFF, 0xFF), "Cancel", app.CancelDictation);
        var done = Round(Ui.Icon(Icons.Check, 16, Palette.Night, stroke: 2.6), Colors.White, "Done: write the email", app.FinishDictation);
        var accent = new SolidColorBrush(Color.FromRgb(0x9E, 0xC2, 0xFF));
        var label = Ui.Row(6, Ui.Icon(Icons.Mail, 15, accent, stroke: 1.8), Ui.Text("Email", 13, accent, FontWeights.SemiBold, wrap: false));
        label.Margin = new Thickness(12, 0, 0, 0);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Children = { cancel, label, wave, time, done } };
        Content = new Border
        {
            Background = new SolidColorBrush(Color.FromArgb(0xF5, 0x1E, 0x1F, 0x22)), CornerRadius = new CornerRadius(24), Height = 48, Padding = new Thickness(7),
            BorderBrush = new SolidColorBrush(Color.FromArgb(0x24, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1), Child = row, Margin = new Thickness(16, 10, 16, 18),
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Colors.Black, Opacity = 0.28, BlurRadius = 22, ShadowDepth = 6, Direction = 270 },
            ToolTip = $"Say what the email should say, then press ✓ (or {Controller.EmailHotkeyLabel})",
        };
        tick.Tick += (_, _) => Animate();
        IsVisibleChanged += (_, _) => { if (IsVisible) tick.Start(); else tick.Stop(); };
        SizeChanged += (_, _) => Place();
    }

    static Button Round(UIElement content, Color bg, string name, Action click)
    {
        var b = new Button { Content = content, Width = 34, Height = 34, Background = new SolidColorBrush(bg), BorderThickness = new Thickness(0), Cursor = Cursors.Hand, ToolTip = name, Focusable = false };
        b.Template = Ui.Template(plain: false, radius: 17);
        b.Click += (_, _) => click();
        Ui.AutomationName(b, name);
        return b;
    }

    public void Begin(DeviceRecorder r)
    {
        recorder = r; started = DateTime.UtcNow; Array.Clear(levels);
        if (!IsVisible) Show();
        Place();
        Animate();
    }

    void Place()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left + (area.Width - ActualWidth) / 2;
        Top = area.Bottom - ActualHeight;
    }

    void Animate()
    {
        if (recorder is null) return;
        frame++;
        var raw = recorder.Level;
        var level = raw <= 0 ? 0 : Math.Clamp((20 * Math.Log10(raw) + 52) / 46, 0, 1);
        Array.Copy(levels, 1, levels, 0, levels.Length - 1);
        levels[^1] = Math.Max(level, levels[^2] * 0.62);
        for (int i = 0; i < bars.Count; i++)
        {
            var shape = 0.55 + 0.45 * Math.Sin(i * 0.9 + frame * 0.35);
            bars[i].Height = 4 + 18 * levels[i] * shape;
            bars[i].Opacity = 0.5 + 0.5 * levels[i];
        }
        time.Text = Languages.Clock((DateTime.UtcNow - started).TotalSeconds);
        if ((DateTime.UtcNow - started).TotalMinutes >= 5) app.FinishDictation();
    }
}
