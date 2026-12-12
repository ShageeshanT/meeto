using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using static Cicada.Strings;

namespace Cicada.App;

static class Records
{
    public static string Meta(Session s, Controller app)
    {
        if (app.Listen.Listening && app.Listen.SessionId == s.Id) return L("正在听");
        var local = s.StartedAt.ToLocalTime();
        var day = local.Date == DateTime.Today || local.Date == DateTime.Today.AddDays(-1)
            ? local.ToString("HH:mm", Culture)
            : local.ToString(L("M月d日"), Culture);
        var parts = new List<string> { day, LF("%@ 分钟", Math.Max(1, (int)Math.Round(s.Duration.TotalMinutes))) };
        if (Places.HeardBoth(s.Lines)) parts.Add(L("电脑和会议室"));
        if (s.Notes?.Todos.Count is > 0 and var n) parts.Add(LF("待办 %@", n));
        return string.Join(" · ", parts);
    }

    public static string Group(Session s)
    {
        var d = s.StartedAt.ToLocalTime().Date;
        var monday = DateTime.Today.AddDays(-(((int)DateTime.Today.DayOfWeek + 6) % 7));
        return d == DateTime.Today ? "Today" : d == DateTime.Today.AddDays(-1) ? "Yesterday" : d.Year == DateTime.Today.Year ? d.ToString("dddd d MMMM", Culture) : d.ToString("d MMMM yyyy", Culture);
    }
}

sealed class MainWindow : Window
{
    readonly Controller app;
    readonly TextBox search = new();
    readonly StackPanel list = new();
    readonly ContentControl detail = new();
    string? selected;
    string tab = "notes";
    double? jumpTo;
    string? jumpLine;
    string? shownKey;
    bool refreshQueued;
    readonly ContentControl pill = new() { VerticalAlignment = VerticalAlignment.Top, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };
    readonly ColumnDefinition listColumn = new() { Width = new GridLength(264) };
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(120) };
    readonly double[] levels = new double[8];
    FrameworkElement? left;
    string? pillKey;
    readonly List<System.Windows.Shapes.Rectangle> bars = [];
    TextBlock? clock;

    public MainWindow(Controller app, string? select = null)
    {
        this.app = app;
        selected = select;
        Title = "Meetings · Meeto";
        Width = 1260; Height = Math.Min(800, SystemParameters.WorkArea.Height - 24); MinWidth = 920; MinHeight = 540;
        Background = Palette.Surface; FontFamily = Palette.Font; Icon = AppIcon.Image;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var placeholder = Ui.Text("Search meetings", 13, Palette.Tertiary, wrap: false);
        placeholder.IsHitTestVisible = false; placeholder.VerticalAlignment = VerticalAlignment.Center; placeholder.Margin = new Thickness(22, 0, 0, 0);
        var glass = Ui.Icon(Icons.Search, 14, Palette.Tertiary);
        glass.HorizontalAlignment = HorizontalAlignment.Left; glass.IsHitTestVisible = false;
        System.Windows.Automation.AutomationProperties.SetName(search, "Search meetings");
        search.TextChanged += (_, _) => { placeholder.Visibility = search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; searchMoved = true; Fill(); };
        Ui.StyleField(search);
        search.FontSize = 13;
        search.Margin = new Thickness(22, 0, 0, 0);
        var inside = new Grid { Children = { glass, search, placeholder } };
        var searchBox = Ui.FieldFrame(inside, search);
        searchBox.Background = Palette.Surface; searchBox.BorderBrush = Palette.Line; searchBox.Height = 34; searchBox.Padding = new Thickness(12, 0, 10, 0);
        searchBox.CornerRadius = new CornerRadius(17); searchBox.Margin = new Thickness(12, 12, 12, 6);
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.F && System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Control) { if (!sidebarOpen) ToggleSidebar(); search.Focus(); search.SelectAll(); e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.Escape && search.IsKeyboardFocused) { search.Text = ""; e.Handled = true; }
            else if (e.Key == System.Windows.Input.Key.Enter && search.IsKeyboardFocused)
            {
                Step(System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.Shift ? -1 : 1);
                e.Handled = true;
            }
        };
        matchText.VerticalAlignment = VerticalAlignment.Center;
        matchText.Typography.NumeralAlignment = FontNumeralAlignment.Tabular;
        var prev = Ui.IconButton(Icons.ChevronUp, L("上一个"), () => Step(-1), Palette.Secondary, 26, 14);
        var next = Ui.IconButton(Icons.Chevron, L("下一个"), () => Step(1), Palette.Secondary, 26, 14);
        prev.Focusable = false; next.Focusable = false;
        var steps = Ui.Row(0, prev, next);
        DockPanel.SetDock(steps, Dock.Right);
        matchBar.Children.Add(steps);
        matchBar.Children.Add(matchText);
        matchBar.Margin = new Thickness(18, 0, 10, 4);
        matchBar.Visibility = Visibility.Collapsed;

        var left = new DockPanel { Background = Palette.Page };
        this.left = left;
        DockPanel.SetDock(searchBox, Dock.Top); left.Children.Add(searchBox);
        DockPanel.SetDock(matchBar, Dock.Top); left.Children.Add(matchBar);
        var folder = Ui.Row(6, Ui.Icon(Icons.Folder, 14, Palette.Secondary, stroke: 1.6), Ui.LinkText("Recordings folder", app.OpenRecordingsFolder, 12.5));
        folder.Margin = new Thickness(18, 8, 0, 12);
        DockPanel.SetDock(folder, Dock.Bottom); left.Children.Add(folder);
        left.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8, 2, 8, 8) });
        sidebar = new Border { Child = left, BorderBrush = Palette.Line, BorderThickness = new Thickness(0, 0, 1, 0) };

        var toggle = Ui.IconButton(Icons.Sidebar, "Show or hide the meetings list", ToggleSidebar, Palette.Body, 36, 18);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(toggle, true);
        var logo = AppIcon.Wordmark(24);
        logo.Margin = new Thickness(8, 0, 0, 0);
        var brand = Ui.Row(2, toggle, logo);
        brand.Margin = new Thickness(10, 0, 0, 0);
        brand.HorizontalAlignment = HorizontalAlignment.Left;
        pill.VerticalAlignment = VerticalAlignment.Center; pill.HorizontalAlignment = HorizontalAlignment.Center; pill.Margin = new Thickness(0);
        System.Windows.Shell.WindowChrome.SetIsHitTestVisibleInChrome(pill, true);
        var bar = new Border { Height = 52, Background = Palette.Surface, BorderBrush = Palette.Line, BorderThickness = new Thickness(0, 0, 0, 1), Child = new Grid { Children = { brand, pill } } };

        var body = new Grid();
        body.ColumnDefinitions.Add(listColumn);
        body.ColumnDefinitions.Add(new ColumnDefinition());
        var right = new Border { Background = Palette.Surface, Child = detail };
        Grid.SetColumn(right, 1);
        body.Children.Add(sidebar); body.Children.Add(right);

        var root = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top);
        root.Children.Add(bar); root.Children.Add(body);
        Content = Ui.Frameless(this, root, captionHeight: 52);
        tick.Tick += (_, _) => { if (app.Listen.Listening) Pill(); else { tick.Stop(); Pill(); } };
        Closed += (_, _) => { tick.Stop(); ClosePlayer(); };
        playTick.Tick += (_, _) => UpdatePlayer();
        barTick.Tick += (_, _) => Bounce();
        Refresh();
    }

    Border? sidebar;
    bool sidebarOpen = true;
    const double SidebarWidth = 264;

    void ToggleSidebar()
    {
        sidebarOpen = !sidebarOpen;
        Log.Debug($"main: sidebar {(sidebarOpen ? "open" : "closed")}");
        Fill();
    }
    public void Select(string id, string page = "notes") { selected = id; tab = page; shownKey = null; Fill(); }

    public void Redraw() { shownKey = null; Fill(); }

    public void Refresh()
    {
        if (refreshQueued) return;
        refreshQueued = true;
        Dispatcher.BeginInvoke(() => { refreshQueued = false; Fill(); });
    }

    static bool Matches(Session s, string q)
    {
        if (q.Length == 0) return true;
        if (SessionStore.DisplayTitle(s).Contains(q, StringComparison.OrdinalIgnoreCase) || (s.Notes?.Summary.Contains(q, StringComparison.OrdinalIgnoreCase) ?? false)) return true;
        var terms = TranscriptSearch.Terms(q, s.Notes?.Terms);
        return s.Lines.Any(l => TranscriptSearch.Matches(l, terms));
    }

    // MARK: Searching inside the shown meeting (#33: a search opens the line, not just the meeting)

    readonly DockPanel matchBar = new();
    readonly TextBlock matchText = Ui.Text("", 12, Palette.Secondary, wrap: false);
    int matchIndex;
    bool searchMoved;

    List<string> SearchTerms(Session? s) => s is null ? [] : TranscriptSearch.Terms(search.Text, s.Notes?.Terms);
    List<string> Found(Session? s) => s is null ? [] : TranscriptSearch.Matches(s.Lines, SearchTerms(s));
    string? CurrentMatch(Session? s) { var f = Found(s); return f.Count == 0 ? null : f[Math.Min(matchIndex, f.Count - 1)]; }
    Session? Shown => selected is null ? null : app.Store.Get(selected);

    void ShowMatches()
    {
        searchMoved = false;
        matchIndex = 0;
        if (Found(Shown).Count > 0) tab = "transcript";
    }

    void Step(int d)
    {
        var n = Found(Shown).Count;
        if (n == 0) return;
        matchIndex = (Math.Min(matchIndex, n - 1) + d + n) % n;
        centredFound = null;
        tab = "transcript";
        UpdateMatchBar();
        ShowDetail();
    }

    void UpdateMatchBar()
    {
        var n = search.Text.Trim().Length == 0 ? 0 : Found(Shown).Count;
        matchBar.Visibility = n > 0 ? Visibility.Visible : Visibility.Collapsed;
        if (n > 0) matchText.Text = LF("本场 %lld / %lld", Math.Min(matchIndex, n - 1) + 1, n);
    }

    public System.Text.Json.Nodes.JsonObject DebugSearch(string? text, int step)
    {
        if (text is not null) search.Text = text; else Step(step);
        var meetings = app.Store.All().Count(s => Matches(s, search.Text.Trim()));
        var found = Found(Shown);
        var at = CurrentMatch(Shown);
        Log.Debug($"main search: \"{search.Text}\" {meetings} meetings, shown {selected ?? "-"} tab={tab} matches={found.Count} at={at ?? "-"}");
        return new() { ["query"] = search.Text, ["meetings"] = meetings, ["shown"] = selected, ["tab"] = tab, ["matches"] = found.Count, ["index"] = found.Count == 0 ? 0 : Math.Min(matchIndex, found.Count - 1) + 1, ["at"] = at };
    }

    void Fill()
    {
        Pill();
        var all = app.Store.All();
        var showList = all.Count > 0 && sidebarOpen;
        listColumn.Width = new GridLength(showList ? SidebarWidth : 0);
        if (sidebar is not null) sidebar.Visibility = showList ? Visibility.Visible : Visibility.Collapsed;
        var q = search.Text.Trim();
        var shown = all.Where(s => Matches(s, q)).ToList();
        list.Children.Clear();
        string? group = null;
        foreach (var s in shown)
        {
            var g = Records.Group(s);
            if (g != group)
            {
                group = g;
                var h = Ui.Text(g, 11.5, Palette.Tertiary, FontWeights.SemiBold, wrap: false);
                h.Margin = new Thickness(10, list.Children.Count == 0 ? 6 : 14, 0, 4);
                list.Children.Add(h);
            }
            list.Children.Add(Item(s));
        }
        if (all.Count == 0) { selected = null; shownKey = null; detail.Content = Welcome(); UpdateMatchBar(); return; }
        if (shown.Count == 0) { shownKey = null; detail.Content = Empty(L("没有找到"), ""); matchBar.Visibility = Visibility.Collapsed; return; }
        if (selected is null || shown.All(s => s.Id != selected)) { selected = shown[0].Id; if (q.Length > 0) searchMoved = true; }
        if (searchMoved) ShowMatches();
        UpdateMatchBar();
        foreach (var child in list.Children.OfType<Button>()) Paint(child);
        if (PageKey() == shownKey) { ShowToast(); return; }
        ShowDetail();
    }

    Button Item(Session s)
    {
        var live = app.Listen.Listening && app.Listen.SessionId == s.Id;
        var title = Ui.Text(SessionStore.ShortTitle(s), 13, Palette.Ink, wrap: false);
        title.TextTrimming = TextTrimming.CharacterEllipsis;
        var local = s.StartedAt.ToLocalTime();
        var time = Ui.Text(live ? "Live" : local.ToString("HH:mm", Culture), 11.5, live ? Palette.Rec : Palette.Tertiary, live ? FontWeights.SemiBold : FontWeights.Normal, wrap: false);
        time.Margin = new Thickness(8, 0, 0, 0); time.VerticalAlignment = VerticalAlignment.Center;
        var row = new DockPanel();
        DockPanel.SetDock(time, Dock.Right);
        row.Children.Add(time);
        if (live) { var dot = Ui.LiveDot(7); dot.Margin = new Thickness(0, 0, 7, 0); DockPanel.SetDock(dot, Dock.Left); row.Children.Add(dot); }
        title.VerticalAlignment = VerticalAlignment.Center;
        row.Children.Add(title);
        var b = new Button
        {
            Tag = s.Id, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch, Padding = new Thickness(10, 7, 10, 7), BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand, Margin = new Thickness(0, 0, 0, 1), Background = Brushes.Transparent, Content = row,
            ToolTip = Preview(s) is { Length: > 0 } note ? note : null,
        };
        b.Template = RowTemplate();
        b.Click += (_, _) =>
        {
            selected = s.Id; tab = "notes";
            if (search.Text.Trim().Length > 0) ShowMatches();
            UpdateMatchBar();
            foreach (var child in list.Children.OfType<Button>()) Paint(child);
            ShowDetail();
        };
        System.Windows.Automation.AutomationProperties.SetName(b, SessionStore.DisplayTitle(s));
        return b;
    }

    static string Preview(Session s)
    {
        var text = s.Notes?.Summary is { Length: > 0 } sum ? sum : s.Lines.FirstOrDefault()?.Shown ?? "";
        return text.Length > 160 ? text[..160].TrimEnd() + "…" : text;
    }

    void Paint(Button b)
    {
        var on = (string)b.Tag == selected;
        b.Background = on ? Palette.AccentPale : Brushes.Transparent;
        if (b.Content is DockPanel d && d.Children.OfType<TextBlock>().LastOrDefault() is { } title)
        {
            title.Foreground = on ? Palette.BrandDeep : Palette.Ink;
            title.FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
        }
    }
    static ControlTemplate RowTemplate()
    {
        var t = new ControlTemplate(typeof(Button));
        var border = new FrameworkElementFactory(typeof(Border), "bg");
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(14));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        border.AppendChild(new FrameworkElementFactory(typeof(ContentPresenter)));
        t.VisualTree = border;
        var hover = new MultiTrigger();
        hover.Conditions.Add(new Condition(UIElement.IsMouseOverProperty, true));
        hover.Conditions.Add(new Condition(Control.BackgroundProperty, Brushes.Transparent));
        hover.Setters.Add(new Setter(Border.BackgroundProperty, Palette.Mica, "bg"));
        t.Triggers.Add(hover);
        return t;
    }

    // MARK: Welcome and the pill

    FrameworkElement Welcome()
    {
        var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MaxWidth = 480, Margin = new Thickness(24, 40, 24, 60) };
        var mark = AppIcon.Wordmark(64);
        mark.HorizontalAlignment = HorizontalAlignment.Center;
        s.Children.Add(mark);
        var left = app.SetupLeft;
        var title = Ui.Heading(left > 0 ? LF("还差 %@ 步就能用", left) : "Your meetings will live here", 26);
        title.HorizontalAlignment = HorizontalAlignment.Center; title.Margin = new Thickness(0, 26, 0, 8);
        s.Children.Add(title);
        var line = Ui.Text(left > 0 ? L("知了把电脑里放出来的会议声音变成字幕和纪要。") : "Start recording when your meeting begins. Meeto writes the notes, lists who does what, and keeps every meeting here.", 15, Palette.Secondary);
        line.TextAlignment = TextAlignment.Center;
        s.Children.Add(line);
        if (left > 0) { s.Children.Add(Checklist()); return s; }

        var label = Ui.Row(10, Ui.Icon(Icons.Mic, 18, Brushes.White, stroke: 1.8), Ui.Text("Start recording", 15, Brushes.White, Palette.Strong, wrap: false),
            new Border { BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 0xFF, 0xFF, 0xFF)), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(6, 0, 6, 1), Child = Ui.Text(Hotkey.Label.Replace('+', ' '), 12, Palette.NightText, wrap: false) });
        var start = Capsule(label, Palette.Brand, null, 48, new Thickness(24, 0, 24, 0), () => _ = app.ToggleListening(), "Start recording");
        start.HorizontalAlignment = HorizontalAlignment.Center; start.Margin = new Thickness(0, 30, 0, 0);
        s.Children.Add(start);
        var sample = Ui.LinkText(L("先听一段示例"), () => _ = app.PlaySample(), 13);
        sample.Foreground = Palette.Secondary; sample.HorizontalAlignment = HorizontalAlignment.Center; sample.Margin = new Thickness(0, 16, 0, 0);
        s.Children.Add(sample);
        return s;
    }

    FrameworkElement Checklist()
    {
        var (key, audio, sample) = app.SetupDone;
        var first = !key ? 0 : !audio ? 1 : !sample ? 2 : 3;
        var ling = app.Ling;
        var broken = app.KeyStepFailed ? ling.Health.Message(ling.ServiceLabel, ling.ServiceHost, ling.Config.TextModel, ling.HearName) : null;
        (string title, string detail, bool done)[] steps =
        [
            (ling.Config.IsLing ? L("接上 Ling") : LF("接上 %@", ling.Config.Name), broken ?? (key ? L("key 已加密存在这台电脑上") : L("识别、翻译和纪要都靠它，约 1 分钟")), key),
            (L("听一下电脑里的声音"), L("放一段测试声音，看音量条动起来"), audio),
            (L("看看效果"), L("一段 9 秒的英文会议，字幕和纪要一句句出来"), sample),
            (L("同声传译"), LF("按住%@说话，线上的人听到翻译后的声音", PushToTalk.Label), false),
        ];
        var list = new StackPanel();
        for (int i = 0; i < steps.Length; i++)
        {
            var (title, detail, done) = steps[i];
            var now = i == first;
            var n = i;
            var failed = i == 0 && broken is not null;
            var disc = new Border
            {
                Width = 26, Height = 26, CornerRadius = new CornerRadius(13), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0),
                Background = done ? Palette.Ink : now ? Palette.Live : Palette.Surface, BorderBrush = done ? Palette.Ink : now ? Palette.Live : Palette.Line, BorderThickness = new Thickness(1),
                Child = done ? Ui.Icon(Icons.Check, 13, Brushes.White, stroke: 2) : Center(Ui.Text(failed ? "!" : (i + 1).ToString(), 12, now ? Brushes.White : Palette.Body, FontWeights.Bold, wrap: false)),
            };
            var head = Ui.Row(8, Ui.Text(title, 14, done ? Palette.Secondary : Palette.Ink, done ? FontWeights.Normal : Palette.Strong, wrap: false));
            if (i == 3) ((StackPanel)head).Children.Add(Ui.Badge(L("可选"), Palette.Surface, Palette.Secondary));
            var line = Ui.Helper(detail);
            if (failed) line.Foreground = Palette.Danger;
            var text = Ui.Stack(1, head, line);
            FrameworkElement? action = failed ? Ui.Button(L("打开设置"), app.ShowAISettings, Ui.Kind.Primary, height: 32)
                : now ? Ui.Button(L("继续设置"), () => app.ShowOnboarding(n), Ui.Kind.Primary, height: 32)
                : i == 3 && first == 3 ? Ui.Button(L("去设置"), () => app.ShowOnboarding(3), height: 32) : null;
            var row = new DockPanel { Margin = new Thickness(0, 14, 0, 14) };
            DockPanel.SetDock(disc, Dock.Left);
            row.Children.Add(disc);
            if (action is not null) { action.Margin = new Thickness(12, 0, 0, 0); DockPanel.SetDock(action, Dock.Right); row.Children.Add(action); }
            row.Children.Add(text);
            list.Children.Add(new Border { BorderBrush = Palette.Line, BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0), Child = row });
        }
        return new Border { Background = Palette.Page, CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 2, 18, 2), Margin = new Thickness(0, 28, 0, 0), Child = list, MinWidth = 440 };
        static FrameworkElement Center(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
    }

    void Pill()
    {
        var listen = app.Listen;
        var live = listen.Listening && listen.SessionId is { } id ? app.Store.Get(id) : null;
        var left = app.SetupLeft;
        var key = live is not null ? (app.Ending is { } e ? $"ending|{app.EndingTitle(e)}|{Controller.EndingLeft(e)}" : "live")
            : left > 0 ? $"setup|{left}" : $"idle|{app.AutoEnded}";
        if (live is not null)
        {
            if (!tick.IsEnabled) tick.Start();
            Array.Copy(levels, 1, levels, 0, levels.Length - 1);
            levels[^1] = Math.Max(listen.Level <= 0 ? 0 : Math.Clamp((20 * Math.Log10(listen.Level) + 50) / 50, 0, 1), levels[^2] * 0.7);
        }
        if (key != pillKey)
        {
            pillKey = key;
            pill.Content = live is not null ? LivePill() : IdlePill(left);
        }
        for (int i = 0; i < bars.Count && i < levels.Length; i++) bars[i].Height = 3 + levels[i] * 12;
        if (clock is not null && live is not null) clock.Text = Languages.Clock((DateTimeOffset.Now - live.StartedAt).TotalSeconds);
    }

    FrameworkElement IdlePill(int left)
    {
        bars.Clear(); clock = null;
        if (left > 0)
        {
            var sep = new Border { Width = 1, Height = 14, Background = Palette.Line, VerticalAlignment = VerticalAlignment.Center };
            var content = Ui.Row(9, AppIcon.Bot(22), Ui.Text("Meeto", 13, Palette.Ink, FontWeights.SemiBold, wrap: false), sep, Ui.Text(LF("还差 %@ 步", left), 13, Palette.AccentText, Palette.Strong, wrap: false), Ui.Text(L("继续设置"), 11, Palette.Secondary, wrap: false));
            return Capsule(content, Palette.Surface, Palette.Line, 32, new Thickness(5, 0, 12, 0),
                () => { if (app.KeyStepFailed && app.Ling.HasKey) app.ShowAISettings(); else app.ShowOnboarding(); }, L("继续设置"));
        }
        var start = Ui.Button(app.AutoEnded ? L("会议已自动结束") : "Start recording", () => _ = app.ToggleListening(), Ui.Kind.Primary, Icons.Mic, 34);
        start.MinWidth = 0; start.Padding = new Thickness(14, 0, 16, 0);
        start.ToolTip = $"Start recording ({Hotkey.Label})";
        var email = Ui.Button("Email by voice", app.DictateEmail, Ui.Kind.Standard, Icons.Mail, 34);
        email.MinWidth = 0; email.Padding = new Thickness(14, 0, 16, 0);
        email.ToolTip = $"Say what to write; Meeto drafts the email ({Controller.EmailHotkeyLabel})";
        foreach (var b in new[] { start, email }) if (b.Content is StackPanel sp) foreach (var t in sp.Children.OfType<TextBlock>()) t.FontSize = 13;
        return Ui.Row(8, start, email);
    }
    FrameworkElement LivePill()
    {
        bars.Clear();
        var mark = AppIcon.Bot(22);
        UIElement state;
        if (app.Ending is { } p)
        {
            clock = null;
            state = Ui.Row(10, mark, Ui.Text(app.EndingTitle(p), 13, Brushes.White, Palette.Strong, wrap: false), Ui.Text(LF("%lld 秒后结束", Controller.EndingLeft(p)), 13, new SolidColorBrush(Color.FromRgb(0xF4, 0xA5, 0x8C)), wrap: false));
        }
        else
        {
            var meter = new StackPanel { Orientation = Orientation.Horizontal, Height = 15, VerticalAlignment = VerticalAlignment.Center };
            for (int i = 0; i < levels.Length; i++)
            {
                var r = new System.Windows.Shapes.Rectangle { Width = 3, Height = 3, RadiusX = 1, RadiusY = 1, Margin = new Thickness(0, 0, 2, 0), VerticalAlignment = VerticalAlignment.Bottom, Fill = Brushes.White };
                bars.Add(r); meter.Children.Add(r);
            }
            clock = Ui.Text("00:00", 13, Brushes.White, wrap: false);
            state = Ui.Row(10, mark, Ui.Dot(Palette.Rec, 7), Ui.Text("Recording", 13, Brushes.White, Palette.Strong, wrap: false), meter, clock);
        }
        var show = Capsule(state, Brushes.Transparent, null, 32, new Thickness(0), app.ShowNotes, L("显示纪要"));
        var end = app.Ending is not null
            ? Capsule(Ui.Text(L("继续记录"), 12, Palette.Ink, Palette.Strong, wrap: false), Brushes.White, null, 24, new Thickness(12, 0, 12, 0), app.KeepRecording, L("继续记录"))
            : Capsule(Ui.Text(L("结束"), 12, Brushes.White, Palette.Strong, wrap: false), new SolidColorBrush(Color.FromRgb(0x2F, 0x32, 0x3A)), null, 24, new Thickness(12, 0, 12, 0), app.RequestStop, L("结束会议"));
        end.Margin = new Thickness(10, 0, 0, 0);
        return new Border { Background = Palette.Night, CornerRadius = new CornerRadius(16), Height = 32, Padding = new Thickness(5, 0, 4, 0), Child = Ui.Row(0, show, end) };
    }

    static Button Capsule(UIElement content, Brush background, Brush? border, double height, Thickness padding, Action click, string name)
    {
        var b = new Button { Content = content, Height = height, Padding = padding, Background = background, BorderBrush = border ?? Brushes.Transparent, BorderThickness = new Thickness(border is null ? 0 : 1), Cursor = System.Windows.Input.Cursors.Hand, Focusable = false };
        var t = new ControlTemplate(typeof(Button));
        var bg = new FrameworkElementFactory(typeof(Border), "bg");
        bg.SetValue(Border.CornerRadiusProperty, new CornerRadius(height / 2));
        foreach (var (dp, path) in new[] { (Border.BackgroundProperty, "Background"), (Border.BorderBrushProperty, "BorderBrush"), (Border.BorderThicknessProperty, "BorderThickness"), (Border.PaddingProperty, "Padding") })
            bg.SetBinding(dp, new System.Windows.Data.Binding(path) { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
        var cp = new FrameworkElementFactory(typeof(ContentPresenter));
        cp.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        bg.AppendChild(cp);
        t.VisualTree = bg;
        var hover = new Trigger { Property = UIElement.IsMouseOverProperty, Value = true };
        hover.Setters.Add(new Setter(UIElement.OpacityProperty, 0.9));
        t.Triggers.Add(hover);
        b.Template = t;
        b.Click += (_, _) => click();
        System.Windows.Automation.AutomationProperties.SetName(b, name);
        return b;
    }

    static FrameworkElement Empty(string title, string hint)
    {
        var s = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        var t = Ui.Text(title, 16, Palette.Ink); t.TextAlignment = TextAlignment.Center; s.Children.Add(t);
        if (hint.Length > 0) { var h = Ui.Text(hint, 13, Palette.Secondary); h.TextAlignment = TextAlignment.Center; h.Margin = new Thickness(0, 6, 0, 0); s.Children.Add(h); }
        return s;
    }

    string? PageKey() => selected is not null && app.Store.Get(selected) is { } cur
        ? $"{selected}|{tab}|{SessionStore.DisplayTitle(cur)}|{cur.Lines.Count}|{cur.Notes?.Covered}|{cur.Notes?.Final}|{app.Listen.Listening}|{app.Notes.GeneratingId == selected}|{cur.HasAudio}|{Recording.Playable(cur)}|{app.Settings.RecordAudio}|{FixKey(cur)}|{cur.Lines.Sum(l => l.Dst?.Length ?? 0)}|{FolderExportUi.Key(app, selected)}|{search.Text.Trim()}|{matchIndex}|{app.Settings.Contacts.Count}|{string.Join(",", app.Settings.Contacts.Values.Select(c => c.Email + c.Phone))}|{string.Join(",", cur.VoiceNames?.Values ?? Enumerable.Empty<string>())}"
        : null;

    void ShowDetail()
    {
        shownKey = PageKey();
        if (selected is null || app.Store.Get(selected) is not { } s) { detail.Content = Empty(L("还没有会议记录"), ""); return; }
        var live = app.Listen.Listening && app.Listen.SessionId == s.Id;
        var thisPage = $"{s.Id}|{tab}";
        double? keep = pageScroll is { } shownScroll && pageScrollKey == thisPage ? shownScroll.VerticalOffset : null;
        double? keepNotes = notesScroll is { } ns && notesScrollKey == s.Id ? ns.VerticalOffset : null;
        redrawing = keep is not null;

        var local = s.StartedAt.ToLocalTime();
        var voices = SpeakerLabels.Numbers(s.Lines).Values.Distinct().Count();
        var parts = new List<string> { local.ToString("ddd d MMM yyyy, HH:mm", Culture), live ? "Recording now" : $"{Math.Max(1, (int)Math.Round(s.Duration.TotalMinutes))} min" };
        if (voices > 1) parts.Add($"{voices} speakers");
        var meta = Ui.Text(string.Join("  ·  ", parts), 12.5, live ? Palette.Rec : Palette.Secondary, wrap: false);
        var metaRow = new WrapPanel { Children = { meta } };
        if (!live && FolderExportUi.Line(app, s) is { } exported) { exported.Margin = new Thickness(14, 0, 0, 0); exported.VerticalAlignment = VerticalAlignment.Center; metaRow.Children.Add(exported); }
        var title = Ui.Heading(SessionStore.ShortTitle(s), 20);
        title.TextWrapping = TextWrapping.NoWrap; title.TextTrimming = TextTrimming.CharacterEllipsis;
        var titleRow = new DockPanel();
        var rename = Ui.IconButton(Icons.Pencil, L("重命名"), () => Rename(s), Palette.Tertiary, 28, 13);
        DockPanel.SetDock(rename, Dock.Right);
        titleRow.Children.Add(rename); titleRow.Children.Add(title);
        titleRow.HorizontalAlignment = HorizontalAlignment.Left;
        var headLeft = new StackPanel { Children = { titleRow, metaRow } };
        metaRow.Margin = new Thickness(0, 3, 0, 0);
        var tools = Tools(s, live);
        tools.VerticalAlignment = VerticalAlignment.Center;
        var head = new DockPanel { Margin = new Thickness(24, 14, 18, 12) };
        DockPanel.SetDock(tools, Dock.Right);
        head.Children.Add(tools); head.Children.Add(headLeft);
        var headBorder = new Border { Child = head, BorderBrush = Palette.Line, BorderThickness = new Thickness(0, 0, 0, 1) };

        if (PlayerArea(s, live) is { } note) { note.Margin = new Thickness(0, 4, 0, 0); headLeft.Children.Add(note); }
        var footer = player is not null ? PlayerFooter() : null;

        var notes = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new Border { Padding = new Thickness(24, 2, 22, 24), Child = Notes(s, live) } };
        notesScroll = notes; notesScrollKey = s.Id;
        if (keepNotes is { } ny) { void KeepN(object? _, RoutedEventArgs __) { notes.Loaded -= KeepN; notes.ScrollToVerticalOffset(ny); } notes.Loaded += KeepN; }
        var notesPane = new DockPanel();
        var nh = PaneHead("AI notes", Icons.Sparkle, live && app.Notes.Status == NotesEngine.State.Updating ? "updating…" : null);
        DockPanel.SetDock(nh, Dock.Top);
        notesPane.Children.Add(nh); notesPane.Children.Add(notes);

        var body = Transcript(s);
        var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = new Border { Padding = new Thickness(22, 2, 22, 20), Child = body } };
        pageScroll = scroll; pageScrollKey = thisPage;
        if (pendingJump is { } jump) { pendingJump = null; jump(scroll); }
        else if (keep is { } y)
        {
            void Keep(object? _, RoutedEventArgs __) { scroll.Loaded -= Keep; scroll.ScrollToVerticalOffset(y); }
            scroll.Loaded += Keep;
        }
        else if (live) scroll.Loaded += (_, _) => scroll.ScrollToEnd();
        scroll.PreviewMouseWheel += (_, _) => UserScrolled();
        scroll.AddHandler(System.Windows.Controls.Primitives.ScrollBar.ScrollEvent, new System.Windows.Controls.Primitives.ScrollEventHandler((_, _) => UserScrolled()), true);
        scroll.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is System.Windows.Input.Key.PageUp or System.Windows.Input.Key.PageDown or System.Windows.Input.Key.Up
                or System.Windows.Input.Key.Down or System.Windows.Input.Key.Home or System.Windows.Input.Key.End) UserScrolled();
        };
        scroll.ManipulationStarted += (_, _) => UserScrolled();
        toastHost.Margin = new Thickness(0, 0, 0, 14);
        toastHost.VerticalAlignment = VerticalAlignment.Bottom; toastHost.HorizontalAlignment = HorizontalAlignment.Center;
        if (toastHost.Parent is Grid old) old.Children.Remove(toastHost);
        var area = new Grid { Children = { scroll, toastHost } };
        if (footer is not null) area.Children.Add(BackToPlaying()); else backButton = null;
        var transcriptPane = new DockPanel();
        var th = PaneHead(s.Lines.Count > 0 ? $"Transcript · {s.Lines.Count}" : "Transcript", Icons.Chat, null);
        DockPanel.SetDock(th, Dock.Top);
        transcriptPane.Children.Add(th);
        if (footer is not null) { DockPanel.SetDock(footer, Dock.Bottom); transcriptPane.Children.Add(footer); }
        transcriptPane.Children.Add(area);

        var panes = new Grid();
        panes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star), MinWidth = 300 });
        panes.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        panes.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star), MinWidth = 300 });
        var split = new Border { Width = 1, Background = Palette.Line };
        Grid.SetColumn(split, 1); Grid.SetColumn(transcriptPane, 2);
        panes.Children.Add(notesPane); panes.Children.Add(split); panes.Children.Add(transcriptPane);

        var whole = new DockPanel();
        DockPanel.SetDock(headBorder, Dock.Top);
        whole.Children.Add(headBorder); whole.Children.Add(panes);
        detail.Content = whole;
        ShowToast();
    }

    ScrollViewer? notesScroll;
    string? notesScrollKey;

    static FrameworkElement PaneHead(string title, string icon, string? status)
    {
        var row = Ui.Row(7, Ui.Icon(icon, 15, Palette.Brand, stroke: 1.8), Ui.Text(title, 13.5, Palette.Ink, FontWeights.SemiBold, wrap: false));
        if (status is not null) row.Children.Add(Ui.Text(status, 12, Palette.Tertiary, wrap: false));
        row.Margin = new Thickness(24, 12, 20, 10);
        return row;
    }
    readonly ContentControl toastHost = new();
    string? toastKey;

    void ShowToast()
    {
        var key = app.Fixes.Toast is { } t ? $"{t.Id}|{app.Fixes.CanUndo}" : null;
        if (key == toastKey && toastHost.Content is not null == (key is not null)) return;
        toastKey = key;
        toastHost.Content = FixViews.Toast(app.Fixes);
    }

    StackPanel Tools(Session s, bool live)
    {
        var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var hasNotes = s.Notes is { IsEmpty: false };
        if (!hasNotes && !live)
        {
            var generating = app.Notes.GeneratingId == s.Id;
            var make = Small(Ui.Button(generating ? L("正在生成…") : L("生成纪要"), () => _ = app.Notes.Generate(s.Id), Ui.Kind.Primary, height: 32));
            make.IsEnabled = !generating;
            tools.Children.Add(make);
        }
        else
        {
            var follow = Small(Ui.Button("Follow-up email", () => app.FollowUpEmail(s.Id), Ui.Kind.Primary, Icons.Mail, height: 32));
            follow.IsEnabled = hasNotes && !live;
            follow.ToolTip = "Meeto drafts a follow-up email from these notes";
            tools.Children.Add(follow);
        }
        Button? copy = null;
        copy = Ui.IconButton(Icons.Copy, "Copy the notes", () =>
        {
            try { Clipboard.SetText(SessionStore.NotesMarkdown(s)); } catch (Exception e) { Log.Debug($"copy: failed {e.GetType().Name}"); return; }
            Done(copy!, Icons.Copy);
        }, Palette.Body, 34, 16);
        copy.IsEnabled = hasNotes;
        tools.Children.Add(Spaced(copy, 6));
        tools.Children.Add(Ui.IconButton(Icons.Export, "Export as a Markdown file", () => Export(s), Palette.Body, 34, 16));
        if (!app.Settings.Local)
        {
            var share = Ui.IconButton(Icons.OpenExternal, L("分享…"), () => app.ShareSheet(s), Palette.Body, 34, 16);
            share.IsEnabled = !live && (s.Lines.Count > 0 || hasNotes);
            tools.Children.Add(share);
        }
        Button? more = null;
        more = Ui.IconButton(Icons.More, "More", () =>
        {
            var menu = new ContextMenu { PlacementTarget = more, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom, FontFamily = Palette.Font };
            var r = new MenuItem { Header = L("重命名") }; r.Click += (_, _) => Rename(s); menu.Items.Add(r);
            var f = new MenuItem { Header = "Open the recordings folder" }; f.Click += (_, _) => app.OpenRecordingsFolder(); menu.Items.Add(f);
            var d = new MenuItem { Header = L("删除"), IsEnabled = !live, Foreground = Palette.Danger }; d.Click += (_, _) => Delete(s); menu.Items.Add(d);
            menu.IsOpen = true;
        }, Palette.Body, 34, 18);
        tools.Children.Add(more);
        return tools;
    }

    static void Done(Button b, string icon)
    {
        b.Content = Ui.Icon(Icons.Check, 16, Palette.Success, stroke: 2.2);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.4) };
        timer.Tick += (_, _) => { b.Content = Ui.Icon(icon, 16, Palette.Body); timer.Stop(); };
        timer.Start();
    }
    static Button Small(Button b) { b.MinWidth = 0; b.Padding = new Thickness(12, 0, 12, 0); return b; }

    Action<ScrollViewer>? pendingJump;

    static T Spaced<T>(T e, double left) where T : FrameworkElement { e.Margin = new Thickness(left, 0, 0, 0); return e; }

    FrameworkElement Notes(Session s, bool live)
    {
        if (s.Notes is not { IsEmpty: false } n)
        {
            var e = Ui.Text(app.Notes.GeneratingId == s.Id ? L("正在整理纪要…") : live ? "Notes appear here while the meeting runs" : L("这场会议还没有纪要"), 13.5, Palette.Secondary);
            e.Margin = new Thickness(0, 8, 0, 0);
            return e;
        }
        var article = new StackPanel();
        void Jump(double t) { jumpTo = t; ShowDetail(); }
        var names = SpeakerLabels.Names(s);
        var known = NotesEngine.KnownNames();
        TextBlock Section(string text, int count = 0)
        {
            var t = Ui.Text(count > 0 ? $"{text}  {count}" : text, 14, Palette.Ink, FontWeights.SemiBold, wrap: false);
            t.Margin = new Thickness(0, 22, 0, 10);
            return t;
        }

        if (n.Summary.Length > 0)
        {
            var sum = Ui.Text(n.Summary, 13.5, Palette.Body);
            sum.LineHeight = 21;
            var card = new Border
            {
                BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(16), Padding = new Thickness(16, 13, 16, 14), Background = Palette.Surface,
                BorderBrush = new LinearGradientBrush(new GradientStopCollection { new(Color.FromRgb(0x7A, 0xA2, 0xFF), 0), new(Color.FromRgb(0xB4, 0x8C, 0xF2), 0.55), new(Color.FromRgb(0xF4, 0xA2, 0xC6), 1) }, new Point(0, 0), new Point(1, 1)),
                Child = new StackPanel { Children = { Ui.Text("Summary", 14, Palette.Ink, FontWeights.SemiBold, wrap: false), Gap(sum, 6) } },
            };
            article.Children.Add(card);
        }

        var people = WhoDoesWhat.Group(n.Todos, names, known);
        if (people.Count > 0)
        {
            article.Children.Add(Section("Action items", n.Todos.Count));
            foreach (var p in people) article.Children.Add(Person(s, p, Jump));
        }

        if (n.Conclusions.Count > 0)
        {
            article.Children.Add(Section("Decisions"));
            foreach (var c in n.Conclusions)
            {
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
                var dot = new System.Windows.Shapes.Ellipse { Width = 5, Height = 5, Fill = Palette.Brand, Margin = new Thickness(4, 8, 12, 0), VerticalAlignment = VerticalAlignment.Top };
                DockPanel.SetDock(dot, Dock.Left);
                row.Children.Add(dot);
                if (c.T is { } at) { var link = Ui.LinkText(Languages.Clock(at), () => Jump(at), 12); link.VerticalAlignment = VerticalAlignment.Top; link.Margin = new Thickness(12, 1, 0, 0); DockPanel.SetDock(link, Dock.Right); row.Children.Add(link); }
                row.Children.Add(Ui.Text(c.Text, 13.5, c.Support == 0 ? Palette.Tertiary : Palette.Ink));
                article.Children.Add(row);
            }
        }

        if (n.Topics.Count > 0)
        {
            article.Children.Add(Section("Chapters"));
            for (int i = 0; i < n.Topics.Count; i++)
            {
                var t = n.Topics[i];
                var start = t.Start;
                var at = Ui.LinkText(Languages.Clock(start), () => Jump(start), 12.5);
                at.TextDecorations = TextDecorations.Underline;
                at.VerticalAlignment = VerticalAlignment.Top; at.Width = 48; at.Margin = new Thickness(0, 1, 0, 0);
                var text = new StackPanel();
                var head = Ui.Row(8, Ui.Text(t.Title, 13.5, Palette.Ink, FontWeights.SemiBold));
                if (live && i == n.Topics.Count - 1) head.Children.Add(Spaced(Ui.Badge("Now"), 6));
                text.Children.Add(head);
                if (t.Summary.Length > 0) text.Children.Add(Gap(Ui.Text(t.Summary, 13, Palette.Secondary), 3));
                var row = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
                DockPanel.SetDock(at, Dock.Left);
                row.Children.Add(at); row.Children.Add(text);
                article.Children.Add(row);
            }
        }
        return article;
    }

    FrameworkElement Person(Session s, PersonTasks p, Action<double> jump)
    {
        var name = p.Unassigned ? "No owner" : p.Name;
        var contact = p.Unassigned ? null : WhoDoesWhat.Find(app.Settings.Contacts, p.Name);
        var title = SessionStore.ShortTitle(s);
        var message = WhoDoesWhat.Message(p, title, s.StartedAt);
        var head = new DockPanel();
        var actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        Button? copy = null;
        copy = Ui.IconButton(Icons.Copy, $"Copy {WhoDoesWhat.FirstName(name)}'s tasks as a message", () => { try { Clipboard.SetText(message); Done(copy!, Icons.Copy); } catch (Exception e) { Log.Debug($"copy: failed {e.GetType().Name}"); } }, Palette.Body, 28, 14);
        var mail = Ui.IconButton(Icons.Mail, contact?.Email is { Length: > 0 } em ? $"Email {em} in Gmail (right-click for Outlook)" : "Open Gmail with the message (right-click for Outlook)",
            () => Controller.Open(Share.Gmail(contact?.Email ?? "", WhoDoesWhat.Subject(title), message)), Palette.Body, 28, 14);
        mail.ContextMenu = PeopleView.MailMenu(contact?.Email ?? "", WhoDoesWhat.Subject(title), message);
        var wa = Ui.IconButton(Icons.Chat, contact?.Phone is { Length: > 0 } ph ? $"Send on WhatsApp to {ph}" : "Send on WhatsApp (pick the chat there)",
            () => Controller.Open(Share.WhatsApp(message, contact?.Phone ?? "")), Palette.Body, 28, 14);
        actions.Children.Add(copy); actions.Children.Add(mail); actions.Children.Add(wa);
        if (!p.Unassigned) actions.Children.Add(Ui.IconButton(Icons.Pencil, contact is null ? "Add email and WhatsApp number" : "Edit email and WhatsApp number", () => PeopleView.EditContact(app, p.Name), Palette.Tertiary, 28, 13));
        DockPanel.SetDock(actions, Dock.Right);
        head.Children.Add(actions);
        FrameworkElement avatar = p.Unassigned
            ? new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(12), Background = Palette.Subtle, Child = Ui.Icon(Icons.People, 13, Palette.Secondary, stroke: 1.6) }
            : Ui.Avatar(name, 24, p.Hue);
        var nameText = Ui.Text(name, 13.5, Palette.Ink, FontWeights.SemiBold, wrap: false);
        nameText.VerticalAlignment = VerticalAlignment.Center;
        var who = Ui.Row(8, avatar, nameText);
        if (contact is { } c && c.Email.Length > 0)
        {
            var email = Ui.Text(c.Email, 12, Palette.Tertiary, wrap: false);
            email.VerticalAlignment = VerticalAlignment.Center;
            email.Margin = new Thickness(8, 1, 0, 0);
            who.Children.Add(email);
        }
        head.Children.Add(who);
        var tasks = new StackPanel { Margin = new Thickness(32, 6, 0, 0) };
        foreach (var t in p.Tasks)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var box = new Border { Width = 14, Height = 14, BorderBrush = Palette.Brand, BorderThickness = new Thickness(1.5), CornerRadius = new CornerRadius(4), Margin = new Thickness(0, 3, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(box, Dock.Left);
            row.Children.Add(box);
            if (t.T is { } at) { var link = Ui.LinkText(Languages.Clock(at), () => jump(at), 12); link.VerticalAlignment = VerticalAlignment.Top; link.Margin = new Thickness(10, 1, 0, 0); DockPanel.SetDock(link, Dock.Right); row.Children.Add(link); }
            row.Children.Add(Ui.Text(t.Text, 13.5, t.Support == 0 ? Palette.Tertiary : Palette.Ink));
            tasks.Children.Add(row);
        }
        return new Border
        {
            Background = Palette.SurfaceAlt, BorderBrush = Palette.StrokeSoft, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
            Padding = new Thickness(12, 9, 8, 6), Margin = new Thickness(0, 0, 0, 8), Child = new StackPanel { Children = { head, tasks } },
        };
    }

    string? editingLine;
    string editingStart = "";

    void EditLine(TranscriptLine l, string start)
    {
        editingLine = l.Id; editingStart = start; tab = "transcript"; jumpLine = l.Id;
        ShowDetail();
    }

    void EditDone() { editingLine = null; ShowDetail(); }

    public void DebugEdit(string id, string line)
    {
        selected = id;
        if (app.Store.Get(id)?.Lines.FirstOrDefault(l => l.Id == line) is { } l) EditLine(l, l.Shown);
    }

    static string FixKey(Session s) => string.Join(",", s.Lines.Where(l => l.Fixes is not null).Select(l => string.Join("", l.Fixes!.Select(f => $"{f.From}>{f.To}{(f.Ask == true ? "?" : "")}{(f.Off == true ? "x" : "")}{(f.User == true ? "u" : "")};"))));

    FrameworkElement Transcript(Session s)
    {
        var body = new StackPanel();
        PlayRow? target = null;
        rows.Clear(); lit = -1; hovered = null;
        Action<double>? play = player is not null ? PlayFrom : null;
        var live = app.Listen.Listening && app.Listen.SessionId == s.Id;
        if (!live && FixViews.Banner(s, app.Fixes, id => { jumpLine = id; ShowDetail(); }, EditLine) is { } banner)
        {
            banner.Margin = new Thickness(0, 0, 0, 14);
            body.Children.Add(banner);
        }
        var nearest = jumpLine is { } jl ? s.Lines.FirstOrDefault(l => l.Id == jl)
            : jumpTo is { } t0 && s.Lines.Count > 0 ? s.Lines.MinBy(l => Math.Abs(l.T - t0)) : null;
        var terms = SearchTerms(s);
        var found = CurrentMatch(s);
        PlayRow? foundRow = null;
        if ((nearest is not null || found is not null) && playing) following = false;
        foreach (var (l, who, ink, place) in NotesWindow.Speakers(s.Lines, app.Settings.SpeakerVoices, SpeakerLabels.Names(s)))
        {
            var editor = editingLine == l.Id ? new FixViews.Editor(l, s.Id, app.Fixes, editingStart, EditDone) : null;
            var line = NotesWindow.TranscriptRow(l, who, ink, place, play, revert: f => app.Fixes.Revert(f, l.Id, s.Id),
                edit: () => EditLine(l, l.Shown), editor: editor, terms: terms, found: l.Id == found);
            var menu = new ContextMenu { FontFamily = Palette.Font };
            var item = new MenuItem { Header = L("改这句…") };
            item.Click += (_, _) => EditLine(l, l.Shown);
            menu.Items.Add(item);
            line.ContextMenu = menu;
            var r = Row(l, (Panel)line, play is not null && editor is null);
            if (ReferenceEquals(l, nearest)) target = r;
            if (l.Id == found) foundRow = r;
            body.Children.Add(r.Card);
        }
        var foundKey = found is null ? null : $"{s.Id}|{search.Text.Trim()}|{found}";
        var centre = foundKey != centredFound || !redrawing;
        centredFound = foundKey;
        if (target is null && centre && foundRow is { Card: var foundCard })
        {
            pendingJump = scroll =>
            {
                void Jump(object? _, RoutedEventArgs __) { foundCard.Loaded -= Jump; Center(foundCard); }
                foundCard.Loaded += Jump;
            };
        }
        if (target is { } marked)
        {
            marked.Marked = true;
            Paint(marked);
            var row = marked.Card;
            pendingJump = scroll =>
            {
                void Jump(object? _, RoutedEventArgs __)
                {
                    row.Loaded -= Jump;
                    var y = row.TransformToAncestor(scroll).Transform(new Point(0, 0)).Y;
                    scroll.ScrollToVerticalOffset(Math.Max(0, scroll.VerticalOffset + y - 24));
                }
                row.Loaded += Jump;
            };
            var fade = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            fade.Tick += (_, _) => { marked.Marked = false; Paint(marked); fade.Stop(); };
            fade.Start();
        }
        jumpTo = null; jumpLine = null;
        if (player is not null) Dispatcher.BeginInvoke(UpdatePlayer, DispatcherPriority.Loaded);
        return body;
    }

    static TextBlock? FindTime(Panel row) =>
        row.Children.OfType<Panel>().FirstOrDefault()?.Children.OfType<TextBlock>().FirstOrDefault(t => (t.Tag as string) == "time");

    sealed class PlayRow(double t, Border card, TextBlock? time, StackPanel bars, bool playable)
    {
        public double T = t;
        public Border Card = card;
        public TextBlock? Time = time;
        public StackPanel Bars = bars;
        public bool Playable = playable, Marked, ShowsPlay;
    }

    PlayRow Row(TranscriptLine l, Panel line, bool playable)
    {
        line.Margin = new Thickness(0, line.Margin.Top, 0, line.Margin.Bottom / 2);
        var bars = new StackPanel { Orientation = Orientation.Horizontal, Height = 12, Width = 13, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(8, line.Margin.Top + 3, 0, 0), Visibility = Visibility.Hidden };
        for (int i = 0; i < 3; i++)
            bars.Children.Add(new System.Windows.Shapes.Rectangle { Width = 3, Height = 8, RadiusX = 1.5, RadiusY = 1.5, Fill = Palette.Live, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(i == 0 ? 0 : 2, 0, 0, 0) });
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition());
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        Grid.SetColumn(bars, 1);
        grid.Children.Add(line); grid.Children.Add(bars);
        var card = new Border
        {
            CornerRadius = new CornerRadius(10), Background = Brushes.Transparent, Child = grid,
            Margin = new Thickness(-10, 0, -10, 0), Padding = new Thickness(10, line.Margin.Bottom, 10, 0),
        };
        var r = new PlayRow(l.T, card, FindTime(line), bars, playable);
        rows.Add(r);
        if (!playable) { bars.Visibility = Visibility.Collapsed; return r; }
        card.MouseEnter += (_, _) => { hovered = r; Paint(r); };
        card.MouseLeave += (_, _) => { if (hovered == r) hovered = null; Paint(r); };
        Point? down = null;
        card.PreviewMouseLeftButtonDown += (_, e) => down = OnLink(e.OriginalSource as DependencyObject, card) ? null : e.GetPosition(card);
        card.MouseLeftButtonUp += (_, e) =>
        {
            if (down is not { } d) return;
            down = null;
            var p = e.GetPosition(card);
            if (Math.Abs(p.X - d.X) > SystemParameters.MinimumHorizontalDragDistance || Math.Abs(p.Y - d.Y) > SystemParameters.MinimumVerticalDragDistance) return;
            PlayFrom(r.T);
        };
        return r;
    }

    static bool OnLink(DependencyObject? d, FrameworkElement stop)
    {
        for (; d is not null && d != stop; d = d is Visual or System.Windows.Media.Media3D.Visual3D ? VisualTreeHelper.GetParent(d) : LogicalTreeHelper.GetParent(d))
            if (d is System.Windows.Controls.Primitives.ButtonBase || d is FrameworkElement { Cursor: var c } && c == System.Windows.Input.Cursors.Hand
                || d is FrameworkContentElement { Cursor: var cc } && cc == System.Windows.Input.Cursors.Hand) return true;
        return false;
    }

    void Paint(PlayRow r)
    {
        var current = lit >= 0 && lit < rows.Count && rows[lit] == r;
        var hover = r.Playable && hovered == r;
        r.Card.Background = current ? Palette.Playing : r.Marked ? Palette.AccentPale : hover ? Palette.Raised : Brushes.Transparent;
        r.Bars.Visibility = current && playing ? Visibility.Visible : r.Playable ? Visibility.Hidden : Visibility.Collapsed;
        if (r.Time is not { } time) return;
        time.Foreground = current || hover ? Palette.Live : time.Tag as string == "time" ? Palette.TimeLink : Palette.Tertiary;
        time.FontWeight = current || hover ? FontWeights.SemiBold : FontWeights.Normal;
        if (r.ShowsPlay == hover) return;
        r.ShowsPlay = hover;
        var clock = Languages.Clock(r.T);
        time.Inlines.Clear();
        if (hover) time.Inlines.Add(new System.Windows.Documents.Run("▶ ") { FontSize = 8, BaselineAlignment = BaselineAlignment.Center });
        time.Inlines.Add(new System.Windows.Documents.Run(clock));
    }

    void Bounce()
    {
        if (lit < 0 || lit >= rows.Count) return;
        var t = Environment.TickCount64 / 1000.0;
        var still = !SystemParameters.ClientAreaAnimation;
        var i = 0;
        foreach (var bar in rows[lit].Bars.Children.OfType<System.Windows.Shapes.Rectangle>())
            bar.Height = 12 * (still ? 0.7 : 0.35 + 0.65 * Math.Abs(Math.Sin(t * 3.5 + i++ * 0.9)));
    }

    // MARK: 回放

    MediaPlayer? player;
    string? playerPath;
    bool playing, opened;
    double speed = 1;
    double? pendingSeek;
    readonly DispatcherTimer playTick = new() { Interval = TimeSpan.FromMilliseconds(200) };
    ScrollViewer? pageScroll;
    string? pageScrollKey;
    bool redrawing;
    string? centredFound;
    readonly List<PlayRow> rows = [];
    int lit = -1;
    PlayRow? hovered;
    readonly DispatcherTimer barTick = new() { Interval = TimeSpan.FromMilliseconds(50) };
    bool following = true;
    Button? backButton;
    TextBlock? backText;
    TextBlock? nowText, lengthText, speedText;
    Border? played;
    FrameworkElement? thumb;
    Grid? track;
    Button? playButton;
    double fallbackLength;

    FrameworkElement? PlayerArea(Session s, bool live)
    {
        FrameworkElement Note(FrameworkElement e) { e.Margin = new Thickness(0, 12, 0, 0); return e; }
        if (live)
        {
            ClosePlayer();
            return app.Settings.RecordAudio ? Note(Ui.Text(L("会议结束后可以回放录音"), 12, Palette.Secondary)) : null;
        }
        var path = Recording.Playable(s);
        if (path is null)
        {
            ClosePlayer();
            if (File.Exists(Recording.Partial(Recording.SystemAudio(s.Id)))) return null;
            if (s.HasAudio || s.SourcePath is not null) return Note(Ui.Text(L("找不到录音，没法播放"), 12, Palette.Secondary));
            if (s.Lines.Count == 0) return null;
            var link = Ui.LinkText(L("保存会议录音"), () => { app.ShowSettings(); app.SettingsPage("privacy"); }, 12);
            return Note(Ui.Row(4, Ui.Text(L("这场会议没存录音 ·"), 12, Palette.Secondary, wrap: false), link));
        }
        if (playerPath != path)
        {
            ClosePlayer();
            playerPath = path;
            opened = false;
            player = new MediaPlayer();
            player.MediaOpened += (_, _) =>
            {
                opened = true;
                if (!playing) player!.Pause();
                if (pendingSeek is { } t) { pendingSeek = null; player!.Position = TimeSpan.FromSeconds(t); }
                UpdatePlayer();
            };
            player.MediaEnded += (_, _) => Ended();
            player.MediaFailed += (_, e) => Log.Debug($"player: failed {e.ErrorException?.GetType().Name} 0x{e.ErrorException?.HResult:X8}");
            player.Open(new Uri(path));
            player.Pause();
            player.SpeedRatio = speed;
        }
        fallbackLength = s.Duration.TotalSeconds;
        return null;
    }

    FrameworkElement PlayerFooter()
    {
        var bar = PlayerBar();
        bar.Margin = new Thickness(16, 6, 16, 12);
        return new Border { Background = Palette.Surface, Child = bar };
    }

    FrameworkElement BackToPlaying()
    {
        backText = Ui.Text("", 13, Brushes.White, FontWeights.SemiBold, wrap: false);
        System.Windows.Documents.Typography.SetNumeralAlignment(backText, FontNumeralAlignment.Tabular);
        var content = Ui.Row(6, Ui.Icon(Icons.Wave, 13, Brushes.White, stroke: 1.8), backText);
        backButton = Capsule(content, Palette.Ink, null, 34, new Thickness(16, 0, 16, 0), Follow, L("回到正在播放"));
        backButton.VerticalAlignment = VerticalAlignment.Bottom;
        backButton.HorizontalAlignment = HorizontalAlignment.Center;
        backButton.Margin = new Thickness(0, 0, 0, 16);
        backButton.Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0x15, 0x17, 0x1C), Opacity = 0.18, BlurRadius = 20, ShadowDepth = 4, Direction = 270 };
        UpdateBack();
        return backButton;
    }

    void UpdateBack()
    {
        if (backButton is null || backText is null) return;
        var show = !following && player is not null && lit >= 0 && lit < rows.Count;
        backButton.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        if (show) backText.Text = L("回到正在播放") + " · " + Languages.Clock(rows[lit].T);
    }

    void UserScrolled()
    {
        if (!following || !playing || player is null) return;
        following = false;
        Log.Debug($"player: stopped following at line {lit}");
        UpdateBack();
    }

    void Follow()
    {
        var was = following;
        following = true;
        UpdateBack();
        if (!was && lit >= 0 && lit < rows.Count) Center(rows[lit].Card);
    }

    Border PlayerBar()
    {
        playButton = Capsule(Ui.Icon(playing ? Icons.Pause : Icons.Play, 13, Brushes.White, fill: true), Palette.Brand, null, 34, new Thickness(0), TogglePlay, playing ? L("暂停") : L("播放"));
        playButton.Width = 34;
        var back = Ui.IconButton(Icons.Back10, "Back 10 seconds", () => Seek(Now() - 10), Palette.Body, 30, 16);
        var fwd = Ui.IconButton(Icons.Fwd10, "Forward 10 seconds", () => Seek(Now() + 10), Palette.Body, 30, 16);
        playButton.ToolTip = playing ? L("暂停") : L("播放");
        nowText = Clock("00:00");
        lengthText = Clock(Languages.Clock(fallbackLength));
        speedText = Ui.Text(SpeedLabel(), 12, Palette.Body, Palette.Strong, wrap: false);
        var speedButton = Capsule(speedText, Palette.Surface, Palette.Line, 26, new Thickness(9, 0, 9, 0), CycleSpeed, L("播放速度"));
        speedButton.ToolTip = L("播放速度");

        var rail = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = Palette.Line, VerticalAlignment = VerticalAlignment.Center };
        played = new Border { Height = 4, CornerRadius = new CornerRadius(2), Background = Palette.Brand, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
        thumb = new System.Windows.Shapes.Ellipse { Width = 14, Height = 14, Fill = Palette.Brand, Stroke = Brushes.White, StrokeThickness = 2.5, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
        track = new Grid { Height = 24, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand, Margin = new Thickness(12, 0, 12, 0), Children = { rail, played, thumb } };
        System.Windows.Automation.AutomationProperties.SetName(track, L("播放"));
        void SeekTo(System.Windows.Input.MouseEventArgs e)
        {
            if (track.ActualWidth <= 0) return;
            var f = Math.Clamp(e.GetPosition(track).X / track.ActualWidth, 0, 1);
            Seek(f * Length());
        }
        track.MouseLeftButtonDown += (_, e) => { track.CaptureMouse(); SeekTo(e); e.Handled = true; };
        track.MouseMove += (_, e) => { if (track.IsMouseCaptured) SeekTo(e); };
        track.MouseLeftButtonUp += (_, _) => track.ReleaseMouseCapture();
        track.SizeChanged += (_, _) => UpdatePlayer();

        var bar = new DockPanel { LastChildFill = true };
        foreach (var (e, dock, left) in new (FrameworkElement, Dock, double)[] { (back, Dock.Left, 0), (playButton, Dock.Left, 4), (fwd, Dock.Left, 4), (nowText, Dock.Left, 12), (speedButton, Dock.Right, 12), (lengthText, Dock.Right, 0) })
        {
            e.VerticalAlignment = VerticalAlignment.Center;
            e.Margin = new Thickness(left, 0, 0, 0);
            DockPanel.SetDock(e, dock);
            bar.Children.Add(e);
        }
        bar.Children.Add(track);
        Dispatcher.BeginInvoke(UpdatePlayer, DispatcherPriority.Loaded);
        return new Border
        {
            Background = Palette.Surface, BorderBrush = Palette.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(26),
            Padding = new Thickness(8, 5, 12, 5), Child = bar,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { Color = Color.FromRgb(0x1B, 0x2A, 0x4D), Opacity = 0.10, BlurRadius = 24, ShadowDepth = 4, Direction = 270 },
        };

        static TextBlock Clock(string text)
        {
            var t = Ui.Text(text, 12, Palette.Secondary, wrap: false);
            System.Windows.Documents.Typography.SetNumeralAlignment(t, FontNumeralAlignment.Tabular);
            return t;
        }
    }

    string SpeedLabel() => speed == 1 ? "1×" : speed == 1.5 ? "1.5×" : "2×";

    double Length() => player is { NaturalDuration.HasTimeSpan: true } p ? p.NaturalDuration.TimeSpan.TotalSeconds : fallbackLength;

    double Now() => pendingSeek ?? player?.Position.TotalSeconds ?? 0;

    void TogglePlay()
    {
        if (player is null) return;
        if (playing) { player.Pause(); playing = false; playTick.Stop(); }
        else { player.Play(); playing = true; playTick.Start(); }
        Log.Debug($"player: {(playing ? "play" : "pause")} at {Now():F1}");
        UpdatePlayer(reveal: playing);
    }

    void PlayFrom(double t)
    {
        if (player is null) return;
        Seek(t);
        player.Play();
        playing = true;
        playTick.Start();
        Log.Debug($"player: play from {t:F1}");
        UpdatePlayer(reveal: true);
    }

    void Seek(double t)
    {
        if (player is null) return;
        t = Math.Clamp(t, 0, Math.Max(0, Length()));
        if (opened) player.Position = TimeSpan.FromSeconds(t); else pendingSeek = t;
        var resume = !following;
        following = true;
        UpdatePlayer();
        if (resume && lit >= 0 && lit < rows.Count) Center(rows[lit].Card);
    }

    void Ended()
    {
        if (player is null) return;
        player.Pause();
        player.Position = TimeSpan.Zero;
        playing = false;
        playTick.Stop();
        UpdatePlayer();
    }

    void CycleSpeed()
    {
        speed = speed == 1 ? 1.5 : speed == 1.5 ? 2 : 1;
        if (player is not null) player.SpeedRatio = speed;
        if (speedText is not null) speedText.Text = SpeedLabel();
    }

    void UpdatePlayer() => UpdatePlayer(false);

    void UpdatePlayer(bool reveal)
    {
        if (player is null) return;
        var now = Now();
        var length = Length();
        if (playing && opened && length > 0 && now >= length) { Ended(); return; }
        if (nowText is not null) nowText.Text = Languages.Clock(now);
        if (lengthText is not null) lengthText.Text = Languages.Clock(length);
        if (playButton is not null)
        {
            var icon = playing ? Icons.Pause : Icons.Play;
            if (playButton.Tag as string != icon)
            {
                playButton.Tag = icon;
                playButton.Content = Ui.Icon(icon, 14, Brushes.White, fill: true);
                playButton.ToolTip = playing ? L("暂停") : L("播放");
                System.Windows.Automation.AutomationProperties.SetName(playButton, playing ? L("暂停") : L("播放"));
            }
        }
        if (track is not null && played is not null && thumb is not null && track.ActualWidth > 0)
        {
            var x = track.ActualWidth * (length > 0 ? Math.Clamp(now / length, 0, 1) : 0);
            played.Width = x;
            thumb.Margin = new Thickness(Math.Max(0, Math.Min(track.ActualWidth - thumb.Width, x - thumb.Width / 2)), 0, 0, 0);
        }
        var at = playing || now > 0 ? rows.FindLastIndex(r => r.T <= now + 0.2) : -1;
        var was = lit;
        lit = at;
        if (was != at && was >= 0 && was < rows.Count) Paint(rows[was]);
        if (at >= 0)
        {
            Paint(rows[at]);
            if (playing && following && (at != was || reveal)) Center(rows[at].Card);
        }
        barTick.IsEnabled = playing && at >= 0;
        UpdateBack();
    }

    void Center(FrameworkElement row)
    {
        if (pageScroll is not { } scroll || !row.IsLoaded) return;
        var y = row.TransformToAncestor(scroll).Transform(new Point(0, 0)).Y;
        scroll.ScrollToVerticalOffset(Math.Max(0, scroll.VerticalOffset + y - (scroll.ViewportHeight - row.ActualHeight) / 2));
    }

    void ClosePlayer()
    {
        playTick.Stop();
        playing = false;
        pendingSeek = null;
        if (player is not null)
        {
            player.Stop();
            player.Close();
            player = null;
        }
        playerPath = null;
        lit = -1;
        barTick.Stop();
        following = true;
    }

    public string PlayerState() => player is null ? "none"
        : $"{(playing ? "playing" : "paused")} {Now():F1}/{Length():F1} x{speed} line {lit}{(lit >= 0 && lit < rows.Count ? $"@{rows[lit].T:F1}" : "")}"
          + $" following {(following ? "yes" : "no")} back {(backButton?.Visibility == Visibility.Visible ? "shown" : "hidden")}"
          + $" hover {(hovered is { } h ? rows.IndexOf(h) : -1)} offset {pageScroll?.VerticalOffset:F0}";

    public void DebugPlay(string arg)
    {
        if (arg == "toggle") TogglePlay();
        else if (arg == "speed") CycleSpeed();
        else if (arg == "follow") Follow();
        else if (arg.StartsWith("row ") && int.TryParse(arg[4..], out var i) && i >= 0 && i < rows.Count && rows[i].Playable) PlayFrom(rows[i].T);
        else if (double.TryParse(arg, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var t)) PlayFrom(t);
    }

    static FrameworkElement Gap(FrameworkElement e, double top) { e.Margin = new Thickness(0, top, 0, 0); return e; }

    static void Flash(Button b, string text)
    {
        var label = ((StackPanel)b.Content).Children.OfType<TextBlock>().Last();
        var was = label.Text;
        label.Text = text;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) => { label.Text = was; timer.Stop(); };
        timer.Start();
    }

    void Export(Session s)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            FileName = SafeName(SessionStore.DisplayTitle(s)) + ".md", Filter = "Markdown (*.md)|*.md", DefaultExt = ".md",
        };
        if (dialog.ShowDialog(this) == true) File.WriteAllText(dialog.FileName, SessionStore.Markdown(s));
    }

    static string SafeName(string name) => string.Concat(name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '-' : c)).Trim();

    void Rename(Session s)
    {
        var notesTitle = s.Notes?.Title;
        var answer = Dialogs.Prompt(this, L("重命名"), SessionStore.DisplayTitle(s), notesTitle is { Length: > 0 } ? LF("清空就用纪要起的名字：%@", notesTitle) : null, L("保存"));
        if (answer is null) return;
        if (answer.Length == 0) app.Store.ResetTitle(s.Id); else app.Store.Rename(s.Id, answer);
    }

    void Delete(Session s)
    {
        if (Dialogs.Confirm(this, L("删除这次会议？"), LF("“%@”的纪要和文字记录都会删掉，没法恢复。", SessionStore.DisplayTitle(s)), L("删除"), danger: true))
        {
            ClosePlayer();
            app.Store.Delete(s.Id);
            app.FolderExport.Deleted(s.Id);
        }
    }
}
