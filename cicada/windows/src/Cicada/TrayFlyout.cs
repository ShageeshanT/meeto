using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static Cicada.Strings;

namespace Cicada.App;

sealed class TrayFlyout : Window
{
    readonly Controller app;
    readonly ContentControl body = new();
    readonly DispatcherTimer clock = new() { Interval = TimeSpan.FromSeconds(1) };
    DateTime hiddenAt;

    public TrayFlyout(Controller app)
    {
        this.app = app;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
        Width = 360 + 2 * Ui.ShadowRoom; SizeToContent = SizeToContent.Height; FontFamily = Palette.Font; Title = L("知了");
        Content = Ui.Floating(body, Palette.Surface, 22);
        Deactivated += (_, _) => { Hide(); hiddenAt = DateTime.UtcNow; };
        KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) Hide(); };
        SizeChanged += (_, _) => Anchor();
        clock.Tick += (_, _) => { if (app.Listen.Listening) Refresh(); };
        IsVisibleChanged += (_, _) => { if (IsVisible) clock.Start(); else clock.Stop(); };
    }

    public void Toggle()
    {
        if (IsVisible) { Hide(); return; }
        if ((DateTime.UtcNow - hiddenAt).TotalMilliseconds < 300) return;
        app.PanelOpened();
        Refresh();
        Show();
        Anchor();
        Activate();
    }

    void Anchor()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left > 0 ? area.Left + 12 - Ui.ShadowRoom : area.Right - ActualWidth - 12 + Ui.ShadowRoom;
        Top = area.Top > 0 ? area.Top + 12 - Ui.ShadowRoom : area.Bottom - ActualHeight - 12 + Ui.ShadowRoom;
    }

    public void Refresh() => body.Content = Build();

    void Do(Action act) { Hide(); act(); }

    FrameworkElement Build()
    {
        var listen = app.Listen;
        var s = app.Settings;
        var stack = new StackPanel { Margin = new Thickness(20, 18, 20, 18) };

        var status = listen.Listening && listen.SessionId is { } sid && app.Store.Get(sid) is { } live
            ? Ui.Row(6, Ui.LiveDot(7), Ui.Text($"Recording · {Languages.Clock((DateTimeOffset.Now - live.StartedAt).TotalSeconds)}", 12.5, Palette.Rec, FontWeights.SemiBold, wrap: false))
            : app.AutoEnded
                ? Ui.Row(6, Ui.Dot(Palette.Tertiary, 7), Ui.Text(L("会议已自动结束"), 12.5, Palette.Secondary, wrap: false))
            : app.Ling.HasKey
                ? Ui.Row(6, Ui.Dot(Palette.Success, 7), Ui.Text(s.Local ? "Ready · runs on this computer" : "Ready", 12.5, Palette.Secondary, wrap: false))
                : Ui.Row(6, Ui.Dot(Palette.Tertiary, 7), Ui.Text(app.Ling.Config.IsLing ? L("还没接上 Ling") : LF("还没接上 %@", app.Ling.Config.Name), 12.5, Palette.Secondary, wrap: false));
        var brand = Ui.Stack(6, AppIcon.Wordmark(30), status);
        var head = Ui.Spread(brand, Ui.IconButton(Icons.Gear, L("打开设置"), () => Do(app.ShowSettings), Palette.Body, 36, 18));
        stack.Children.Add(head);

        if (app.Updates.Available is { } update)
        {
            var size = update.Size > 0 ? $"{update.Size / 1_048_576.0:0} MB · " : "";
            var detail = app.UpdateProgress is { } p0 ? LF("正在下载 %@：%lld%%", update.Version, (long)(p0 * 100))
                : app.UpdateFailure is { } f ? (app.UpdatePageOpened ? LF("没能自动更新：%@。已打开下载页", f) : LF("没能自动更新：%@", f))
                : size + SettingsWindow.UpdateHint(update);
            var text = Ui.Stack(2, Ui.Text(LF("新版本 %@", update.Version), 13, Palette.Ink, Palette.Strong, wrap: false), Ui.Text(detail, 11, Palette.Secondary), Ui.LinkText(L("更新说明"), () => Do(app.OpenReleaseNotes), 11));
            var download = Ui.Button(update.Setup is null ? L("下载") : app.UpdateFailure is null ? L("安装") : L("重试"), app.InstallUpdate, Ui.Kind.Primary, height: 32);
            download.IsEnabled = app.UpdateProgress is null;
            stack.Children.Add(Strip(text, download));
        }

        if (app.AIProblem() is { } ai)
            stack.Children.Add(Strip(Ui.Stack(2, Ui.Text(ai.Title, 13, Palette.AccentText, Palette.Strong), Ui.Text(ai.Detail, 11, Palette.Secondary)),
                Ui.Button(L("打开设置"), () => Do(app.ShowAISettings), Ui.Kind.Primary, height: 32)));

        var main = new StackPanel { Margin = new Thickness(0, 18, 0, 0) };
        if (listen.Listening && app.Ending is { } p)
        {
            var strip = Ui.Stack(3, Ui.Text(app.EndingTitle(p), 13, Palette.Ink, FontWeights.SemiBold), Ui.Text(LF("%lld 秒后结束会议并整理纪要", Controller.EndingLeft(p)), 12, Palette.Secondary));
            var keep = Ui.Row(8, Ui.Button(L("继续记录"), app.KeepRecording, Ui.Kind.Primary, height: 34), Ui.Button(L("现在结束"), () => { Hide(); _ = app.StopListening(); }, height: 34));
            keep.Margin = new Thickness(0, 10, 0, 0);
            strip.Children.Add(keep);
            main.Children.Add(new Border { Background = Palette.AccentPale, CornerRadius = new CornerRadius(16), Padding = new Thickness(14), Margin = new Thickness(0, 0, 0, 10), Child = strip });
        }
        if (listen.Listening)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            grid.ColumnDefinitions.Add(new ColumnDefinition());
            var end = Ui.Button("End meeting", () => Do(app.RequestStop), Ui.Kind.Danger, Icons.Stop, 48, iconFill: true);
            var show = Ui.Button(app.NotesVisible ? "Minimize" : "Show notes", () => Do(app.ToggleNotes), Ui.Kind.Standard, Icons.Notes, 48);
            Grid.SetColumn(show, 2);
            grid.Children.Add(end); grid.Children.Add(show);
            main.Children.Add(grid);
        }
        else
        {
            var start = Ui.Button("Start recording", () => Do(() => _ = app.ToggleListening()), Ui.Kind.Primary, Icons.Mic, 52);
            main.Children.Add(start);
        }
        var email = Ui.Button("Email by voice", () => Do(app.DictateEmail), Ui.Kind.Standard, Icons.Mail, 46);
        email.Margin = new Thickness(0, 10, 0, 0);
        main.Children.Add(email);
        var keys = Ui.Row(6, Ui.Text("Shortcuts", 12, Palette.Tertiary, wrap: false), Ui.Keycap(Hotkey.Label.Replace('+', ' ')), Ui.Text("record", 12, Palette.Tertiary, wrap: false),
                          Ui.Keycap(Controller.EmailHotkeyLabel.Replace('+', ' ')), Ui.Text("email", 12, Palette.Tertiary, wrap: false));
        keys.HorizontalAlignment = HorizontalAlignment.Center; keys.Margin = new Thickness(0, 12, 0, 0);
        main.Children.Add(keys);
        stack.Children.Add(main);

        stack.Children.Add(Rule());
        var micText = Ui.Stack(2, Ui.Text("Your microphone", 14, Palette.Ink, Palette.Strong, wrap: false),
                               Ui.Text(app.MicOn ? "On · your own voice is recorded too" : "Off · records the meeting app only", 12, Palette.Secondary));
        stack.Children.Add(Ui.Spread(micText, MicButton(app, panel: true)));
        if (app.HybridMicDenied)
            stack.Children.Add(Strip(Ui.Stack(2, Ui.Text(L("听会议室要先允许麦克风"), 13, Palette.AccentText, Palette.Strong), Ui.Text(L("电脑声音照常在记"), 11, Palette.Secondary)),
                Ui.Button(L("去设置"), () => Do(() => Controller.Open("ms-settings:privacy-microphone")), Ui.Kind.Primary, height: 32)));

        if (!s.Local)
        {
            var spoken = Languages.Targets.FirstOrDefault(t => t.Code == Languages.FromSystem(System.Globalization.CultureInfo.CurrentUICulture.Name))?.Code;
            var target = s.Target == "system" ? spoken ?? "zh-Hans" : s.Target;
            stack.Children.Add(Gap(ChoiceRow(L("翻译成"), Ui.TargetName(target), s.Target == "system" ? L("跟随系统") : null, Ui.TargetOptions(), s.Target, app.SetTarget), 14));
            stack.Children.Add(Rule());
            var cable = Endpoints.Cable() is not null;
            var speakState = s.Speak && cable && app.Ling.HasKey
                ? (UIElement)Ui.Text(L("线上的人听得到你"), 12, Palette.Success, wrap: false)
                : Ui.LinkText(s.Speak ? L("去设置") : L("打开"), () => Do(app.ShowSettings), 12);
            stack.Children.Add(Ui.Spread(Ui.Text(L("同声传译"), 14, Palette.Ink, Palette.Strong, wrap: false), speakState));
        }

        stack.Children.Add(Rule());
        var foot = new Grid();
        foot.ColumnDefinitions.Add(new ColumnDefinition());
        foot.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
        foot.ColumnDefinitions.Add(new ColumnDefinition());
        var records = Ui.Button("Meetings", () => Do(app.ShowRecords), Ui.Kind.Standard, Icons.List, 42);
        var quit = Ui.Button(L("退出"), () => Do(() => _ = app.Quit()), Ui.Kind.Standard, Icons.Power, 42);
        Grid.SetColumn(quit, 2);
        foot.Children.Add(records); foot.Children.Add(quit);
        stack.Children.Add(foot);
        return stack;
    }

    static FrameworkElement Strip(FrameworkElement text, Button action)
    {
        var dock = new DockPanel();
        action.VerticalAlignment = VerticalAlignment.Center; action.Margin = new Thickness(10, 0, 0, 0); action.MinWidth = 0; action.Padding = new Thickness(14, 0, 14, 0);
        DockPanel.SetDock(action, Dock.Right);
        dock.Children.Add(action); dock.Children.Add(text);
        return new Border { Background = Palette.AccentPale, CornerRadius = new CornerRadius(14), Padding = new Thickness(12), Margin = new Thickness(0, 14, 0, 0), Child = dock };
    }

    public static Button MicButton(Controller app, bool panel)
    {
        var on = app.MicOn;
        var kind = on ? (panel ? Ui.Kind.Standard : Ui.Kind.Pale) : (panel ? Ui.Kind.Primary : Ui.Kind.Standard);
        var b = Ui.Button(on ? "Turn off" : "Turn on", () => app.SetMic(!on), kind, on ? Icons.Mic : Icons.MicOff, 34);
        b.MinWidth = 0; b.Padding = new Thickness(12, 0, 12, 0); b.VerticalAlignment = VerticalAlignment.Center;
        return b;
    }

    static FrameworkElement Gap(FrameworkElement e, double top) { e.Margin = new Thickness(e.Margin.Left, top, e.Margin.Right, e.Margin.Bottom); return e; }

    static FrameworkElement Rule() => new Border { Height = 1, Background = Palette.Line, Margin = new Thickness(0, 18, 0, 16) };

    static FrameworkElement DarkKey(string keys) => new Border
    {
        BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5),
        Padding = new Thickness(6, 1, 6, 2), Child = Ui.Text(keys, 12, Palette.NightText, wrap: false),
    };

    FrameworkElement ChoiceRow(string label, string value, string? tag, IEnumerable<(string value, string label)> options, string selected, Action<string> changed)
    {
        var name = Ui.Text(label, 13, Palette.Secondary, wrap: false);
        name.MinWidth = 76; name.Margin = new Thickness(0, 0, 12, 0);
        var shown = Ui.Row(8, Ui.Text(value, 15, Palette.Ink, wrap: false));
        if (tag is not null) ((StackPanel)shown).Children.Add(Gap2(Ui.Badge(tag)));
        var chevron = Ui.Icon(Icons.Chevron, 14, Palette.Secondary, stroke: 1.6);
        var dock = new DockPanel();
        DockPanel.SetDock(name, Dock.Left); DockPanel.SetDock(chevron, Dock.Right);
        dock.Children.Add(name); dock.Children.Add(chevron); dock.Children.Add(shown);
        name.VerticalAlignment = VerticalAlignment.Center;
        var b = new Button { Content = dock, Height = 52, HorizontalAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(14, 0, 14, 0), Background = Palette.Mica, BorderThickness = new Thickness(0), Cursor = System.Windows.Input.Cursors.Hand, HorizontalContentAlignment = HorizontalAlignment.Stretch };
        b.Template = Surface(12, dim: false);
        b.Click += (_, _) =>
        {
            var menu = new ContextMenu { PlacementTarget = b, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, FontFamily = Palette.Font, MinWidth = b.ActualWidth };
            foreach (var (v, text) in options)
            {
                var item = new MenuItem { Header = text, IsCheckable = true, IsChecked = v == selected };
                item.Click += (_, _) => { changed(v); Refresh(); };
                menu.Items.Add(item);
            }
            menu.IsOpen = true;
        };
        System.Windows.Automation.AutomationProperties.SetName(b, $"{label} {value}");
        return b;
        static FrameworkElement Gap2(FrameworkElement e) { e.Margin = new Thickness(8, 0, 0, 0); return e; }
    }

    FrameworkElement Tile(string view, string label, FrameworkElement picture)
    {
        var on = app.Settings.View == view;
        var content = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Children = { picture, Gap(Ui.Text(label, 13, Palette.Ink, wrap: false), 8) } };
        ((FrameworkElement)content.Children[1]).HorizontalAlignment = HorizontalAlignment.Center;
        var b = new Button
        {
            Content = content, Height = 76, HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(view == "notes" ? 0 : 4, 0, view == "notes" ? 4 : 0, 0),
            Background = on ? Palette.Surface : Palette.Mica, BorderBrush = on ? Palette.Ink : Brushes.Transparent, BorderThickness = new Thickness(on ? 2 : 0),
            Cursor = System.Windows.Input.Cursors.Hand,
        };
        b.Template = Surface(12, dim: false);
        b.Click += (_, _) => { app.SetView(view); Refresh(); };
        System.Windows.Automation.AutomationProperties.SetName(b, label);
        return b;
    }

    static FrameworkElement NotesPicture() => Frame(new StackPanel { Margin = new Thickness(5, 5, 5, 0), Children = { Bar(16), Bar(12), Bar(14) } });
    static FrameworkElement BarPicture() => Frame(new Border { Height = 4, Width = 16, CornerRadius = new CornerRadius(1), Background = Palette.Body, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 4) });
    static FrameworkElement Bar(double w) => new Border { Height = 1.5, Width = w, Background = Palette.Body, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 3) };
    static FrameworkElement Frame(UIElement inside) => new Border
    {
        Width = 30, Height = 22, CornerRadius = new CornerRadius(3), BorderBrush = Palette.Secondary, BorderThickness = new Thickness(1.2), Background = Brushes.White,
        HorizontalAlignment = HorizontalAlignment.Center, Child = inside,
    };

    static ControlTemplate Surface(double radius, bool dim)
    {
        var t = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border), "bg");
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
        foreach (var (dp, path) in new[] { (Border.BackgroundProperty, "Background"), (Border.BorderBrushProperty, "BorderBrush"), (Border.BorderThicknessProperty, "BorderThickness"), (Border.PaddingProperty, "Padding") })
            border.SetBinding(dp, new System.Windows.Data.Binding(path) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var content = new FrameworkElementFactory(typeof(ContentPresenter));
        content.SetBinding(ContentPresenter.HorizontalAlignmentProperty, new System.Windows.Data.Binding("HorizontalContentAlignment") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(content);
        t.VisualTree = border;
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        if (dim) hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.9));
        else hover.Setters.Add(new Setter(Border.BackgroundProperty, Palette.Selected, "bg"));
        t.Triggers.Add(hover);
        return t;
    }
}
