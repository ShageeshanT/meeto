using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Cicada.App;

/// "Who does what": every task from the notes, grouped by the person who owns it,
/// with one-click Copy, Email (Gmail) and WhatsApp for sending each person their own list.
static class PeopleView
{
    public static FrameworkElement Build(Controller app, Session s, IReadOnlyList<NoteItem> todos, bool compact)
    {
        var people = WhoDoesWhat.Group(todos, SpeakerLabels.Names(s), NotesEngine.KnownNames());
        var stack = new StackPanel();
        if (people.Count == 0)
        {
            var empty = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(12, compact ? 28 : 48, 12, 0), MaxWidth = 380 };
            var disc = new Border { Width = 56, Height = 56, CornerRadius = new CornerRadius(28), Background = Palette.AccentPale, Child = Ui.Icon(Icons.People, 26, Palette.Brand, stroke: 1.6), HorizontalAlignment = HorizontalAlignment.Center };
            empty.Children.Add(disc);
            var t = Ui.Heading("No tasks yet", 16); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 14, 0, 6);
            empty.Children.Add(t);
            var h = Ui.Text("When someone gets a task in the meeting, like “Nimal, can you send the slides by Friday?”, it shows up here under their name, ready to send to them.", 13, Palette.Secondary);
            h.TextAlignment = TextAlignment.Center; h.LineHeight = 19;
            empty.Children.Add(h);
            stack.Children.Add(empty);
            return stack;
        }
        var title = SessionStore.ShortTitle(s);
        var head = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
        Button? all = null;
        all = Small("Copy all", Icons.Copy, () => Copy(all!, WhoDoesWhat.All(people, title, s.StartedAt)));
        DockPanel.SetDock(all, Dock.Right);
        head.Children.Add(all);
        var named = people.Count(p => !p.Unassigned);
        head.Children.Add(Ui.Stack(2, Ui.Heading("Who does what", compact ? 16 : 18),
            Ui.Text(named == 0 ? "No owner was named for these tasks" : named == 1 ? "1 person has tasks from this meeting" : $"{named} people have tasks from this meeting", 12.5, Palette.Secondary)));
        stack.Children.Add(head);
        foreach (var p in people) stack.Children.Add(Card(app, s, p, title));
        return stack;
    }

    static FrameworkElement Card(Controller app, Session s, PersonTasks p, string title)
    {
        var name = p.Unassigned ? WhoDoesWhat.Nobody : p.Name;
        var contact = p.Unassigned ? null : WhoDoesWhat.Find(app.Settings.Contacts, p.Name);
        var who = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        who.Children.Add(Ui.Text(name, 15, Palette.Ink, FontWeights.SemiBold, wrap: false));
        var detail = contact is { } c && (c.Email.Length > 0 || c.Phone.Length > 0)
            ? string.Join(" · ", new[] { c.Email, c.Phone }.Where(x => x.Length > 0))
            : p.Tasks.Count == 1 ? "1 task" : $"{p.Tasks.Count} tasks";
        who.Children.Add(Ui.Text(detail, 12, Palette.Tertiary, wrap: false));
        var top = new DockPanel();
        FrameworkElement avatar = p.Unassigned
            ? new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18), Background = Palette.Subtle, Child = Ui.Icon(Icons.People, 18, Palette.Secondary, stroke: 1.6) }
            : Ui.Avatar(name, 36, p.Hue);
        DockPanel.SetDock(avatar, Dock.Left);
        top.Children.Add(avatar);
        if (!p.Unassigned)
        {
            var edit = Ui.IconButton(Icons.Pencil, contact is null ? "Add email and phone" : "Edit email and phone", () => EditContact(app, p.Name), Palette.Tertiary, 30, 14);
            DockPanel.SetDock(edit, Dock.Right);
            top.Children.Add(edit);
        }
        top.Children.Add(who);

        var tasks = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        foreach (var t in p.Tasks)
        {
            var row = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var box = new Border { Width = 16, Height = 16, BorderBrush = Palette.Brand, BorderThickness = new Thickness(1.6), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 2, 10, 0), VerticalAlignment = VerticalAlignment.Top };
            DockPanel.SetDock(box, Dock.Left);
            row.Children.Add(box);
            var text = Ui.Text(t.Text, 14, Palette.Ink);
            text.LineHeight = 20;
            row.Children.Add(text);
            tasks.Children.Add(row);
        }

        var message = WhoDoesWhat.Message(p, title, s.StartedAt);
        var actions = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        Button? copy = null;
        copy = Small("Copy", Icons.Copy, () => Copy(copy!, message));
        actions.Children.Add(copy);
        var email = Small("Email", Icons.Mail, () => Controller.Open(Share.Gmail(contact?.Email ?? "", WhoDoesWhat.Subject(title), message)));
        email.ToolTip = contact?.Email is { Length: > 0 } em ? $"Open Gmail with a message to {em} (right-click for Outlook)" : "Open Gmail with the message ready (right-click for Outlook)";
        email.ContextMenu = MailMenu(contact?.Email ?? "", WhoDoesWhat.Subject(title), message);
        actions.Children.Add(Spaced(email));
        var wa = Small("WhatsApp", Icons.Chat, () => Controller.Open(Share.WhatsApp(message, contact?.Phone ?? "")));
        wa.ToolTip = contact?.Phone is { Length: > 0 } ph ? $"Open WhatsApp with a message to {ph}" : "Open WhatsApp with the message ready; pick the chat there";
        actions.Children.Add(Spaced(wa));

        var body = new StackPanel { Children = { top, tasks, actions } };
        return new Border
        {
            Background = Palette.Surface, BorderBrush = Palette.Line, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(18),
            Padding = new Thickness(16, 14, 16, 12), Margin = new Thickness(0, 0, 0, 12), Child = body,
        };
    }

    public static ContextMenu MailMenu(string to, string subject, string body)
    {
        var menu = new ContextMenu { FontFamily = Palette.Font };
        void Item(string text, string url) { var i = new MenuItem { Header = text }; i.Click += (_, _) => Controller.Open(url); menu.Items.Add(i); }
        Item("Open in Gmail", Share.Gmail(to, subject, body));
        Item("Open in Outlook", Share.Outlook(to, subject, body));
        Item("Open in my email app", Share.MailTo(to, subject, body));
        return menu;
    }

    public static Button Small(string label, string icon, Action click, Ui.Kind kind = Ui.Kind.Standard)
    {
        var b = Ui.Button(label, click, kind, icon, 32);
        b.MinWidth = 0; b.Padding = new Thickness(12, 0, 14, 0); b.HorizontalAlignment = HorizontalAlignment.Left;
        if (b.Content is StackPanel sp) foreach (var t in sp.Children.OfType<TextBlock>()) t.FontSize = 13;
        return b;
    }

    static T Spaced<T>(T e) where T : FrameworkElement { e.Margin = new Thickness(8, 0, 0, 0); return e; }

    public static void Copy(Button b, string text)
    {
        try { Clipboard.SetText(text); } catch (Exception e) { Log.Debug($"people: copy failed {e.GetType().Name}"); return; }
        if (b.Content is not StackPanel sp || sp.Children.OfType<TextBlock>().LastOrDefault() is not { } label) return;
        var was = label.Text;
        label.Text = "Copied";
        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
        timer.Tick += (_, _) => { label.Text = was; timer.Stop(); };
        timer.Start();
    }

    public static void EditContact(Controller app, string name)
    {
        var current = WhoDoesWhat.Find(app.Settings.Contacts, name) ?? new Contact();
        var dialog = new ContactDialog(name, current);
        if (dialog.ShowDialog() != true) return;
        var key = app.Settings.Contacts.Keys.FirstOrDefault(k => string.Equals(k.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)) ?? name.Trim();
        if (dialog.Email.Length == 0 && dialog.Phone.Length == 0) app.Settings.Contacts.Remove(key);
        else app.Settings.Contacts[key] = new Contact { Email = dialog.Email, Phone = dialog.Phone };
        app.Settings.Save();
        app.ContactsChanged();
    }
}

sealed class ContactDialog : Window
{
    readonly TextBox email = new(), phone = new();
    public string Email => email.Text.Trim();
    public string Phone => phone.Text.Trim();

    public ContactDialog(string name, Contact current)
    {
        Title = $"{name} · contact"; Width = 420; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen; FontFamily = Palette.Font; Background = Palette.Surface; Topmost = true;
        Icon = AppIcon.Image;
        email.Text = current.Email; phone.Text = current.Phone;
        var error = Ui.Text("", 12, Palette.Danger);
        var save = Ui.Button("Save", () =>
        {
            if (Email.Length > 0 && !Share.LooksLikeEmail(Email)) { error.Text = "That email address doesn't look right."; return; }
            DialogResult = true;
        }, Ui.Kind.Primary, height: 38);
        var cancel = Ui.Button("Cancel", () => DialogResult = false, height: 38);
        var buttons = Ui.Row(8, cancel, save);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        var stack = new StackPanel { Margin = new Thickness(24, 22, 24, 20) };
        stack.Children.Add(Ui.Row(12, Ui.Avatar(name, 40), Ui.Stack(2, Ui.Heading(name, 17), Ui.Text("Saved on this computer only", 12, Palette.Tertiary, wrap: false))));
        stack.Children.Add(Label("Email", 18));
        stack.Children.Add(Ui.Field(email));
        stack.Children.Add(Label("WhatsApp number, with country code", 12));
        stack.Children.Add(Ui.Field(phone));
        error.Margin = new Thickness(0, 8, 0, 0);
        stack.Children.Add(error);
        buttons.Margin = new Thickness(0, 14, 0, 0);
        stack.Children.Add(buttons);
        Content = stack;
        Loaded += (_, _) => { email.Focus(); email.SelectAll(); };
    }

    static FrameworkElement Label(string text, double top) { var t = Ui.Text(text, 12.5, Palette.Secondary, FontWeights.SemiBold, wrap: false); t.Margin = new Thickness(0, top, 0, 6); return t; }
}
