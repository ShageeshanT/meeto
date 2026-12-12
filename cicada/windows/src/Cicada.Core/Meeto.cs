using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Cicada;

public sealed class Contact
{
    [JsonPropertyName("email")] public string Email { get; set; } = "";
    [JsonPropertyName("phone")] public string Phone { get; set; } = "";
}

public sealed record PersonTasks(string Name, int Hue, List<NoteItem> Tasks)
{
    public bool Unassigned => Name.Length == 0;
}

public static class WhoDoesWhat
{
    public const string Nobody = "Unassigned";

    public static string OwnerName(string? owner, IReadOnlyDictionary<int, string> names)
    {
        if (string.IsNullOrWhiteSpace(owner)) return "";
        var o = owner.Trim();
        if (o.StartsWith("说话人", StringComparison.Ordinal) && int.TryParse(o[3..].Trim(), out var n))
            return names.TryGetValue(n, out var name) && name.Length > 0 ? name : $"Speaker {n}";
        if (o.StartsWith("Speaker ", StringComparison.OrdinalIgnoreCase) && int.TryParse(o[8..].Trim(), out var m) && names.TryGetValue(m, out var named) && named.Length > 0)
            return named;
        return o switch { "你" => "You", "对方" or "未识别" => "", _ => o };
    }

    static readonly string[] joins = [",", "，", "、", " & ", " and ", " 和 ", "/", ";"];

    public static List<string> People(string who)
    {
        var parts = new List<string> { who };
        foreach (var j in joins)
            parts = parts.SelectMany(p => p.Split(j, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToList();
        return parts.Where(p => p.Length > 0 && p.Length <= 40).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static List<PersonTasks> Group(Session s) => Group(s.Notes?.Todos ?? [], SpeakerLabels.Names(s), NotesEngine.KnownNames());

    static readonly HashSet<string> notNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "the", "a", "an", "all", "everyone", "everybody", "team", "we", "they", "he", "she", "i", "you", "someone", "each", "both", "our", "this", "that", "next",
        "fix", "send", "review", "report", "shorten", "check", "help", "update", "prepare", "book", "schedule", "draft", "follow", "share", "call", "email",
        "create", "set", "finish", "complete", "make", "write", "test", "deploy", "plan", "organize", "organise", "confirm", "contact", "find", "get", "look",
        "research", "discuss", "move", "add", "remove", "investigate", "ensure", "ask", "tell", "remind", "have", "need", "needs", "let", "please",
        "client", "clients", "customer", "management", "marketing", "sales", "design", "engineering", "dev", "developer", "developers", "qa", "hr",
        "finance", "legal", "ops", "support", "manager", "lead", "it", "admin", "board",
    };
    static readonly Regex asked = new(@"^(?i:ask|tell|remind|get|have)\s+(?<n>\p{Lu}[\p{L}'’-]+(?:\s+(?:and|&)\s+\p{Lu}[\p{L}'’-]+)?)\b");
    static readonly Regex subject = new(@"^(?<n>\p{Lu}[\p{L}'’-]+(?:\s+(?:and|&)\s+\p{Lu}[\p{L}'’-]+)?)(?:\s+(?:to|will|should|must|needs to|has to|is to|sends|fixes|owns|handles)\s|:)");

    /// When the notes didn't name an owner, the task's own words often do: "Nimal to fix…", "Ask Priya to…".
    public static string Guess(string text, IReadOnlyList<string> known, IReadOnlyDictionary<int, string> names)
    {
        var t = text.Trim();
        foreach (var m in new[] { asked.Match(t), subject.Match(t) })
            if (m.Success && m.Groups["n"].Value is { Length: > 0 } n && People(n).All(p => !notNames.Contains(p))) return n;
        foreach (var k in known.Concat(names.Values))
            if (k.Trim().Length > 1 && Regex.IsMatch(t, $@"(?<!\p{{L}}){Regex.Escape(k.Trim())}(?!\p{{L}})", RegexOptions.IgnoreCase)) return k.Trim();
        return "";
    }

    public static string Owner(NoteItem t, IReadOnlyDictionary<int, string> names, IReadOnlyList<string>? known = null)
    {
        var who = OwnerName(t.Owner, names);
        if (who.Length == 0 || who.StartsWith("Speaker ", StringComparison.Ordinal))
        {
            var guess = Guess(t.Text, known ?? [], names);
            if (guess.Length > 0) who = guess;
        }
        return who;
    }

    public static List<PersonTasks> Group(IEnumerable<NoteItem> todos, IReadOnlyDictionary<int, string> names, IReadOnlyList<string>? known = null)
    {
        var named = new List<PersonTasks>();
        var nobody = new PersonTasks("", 0, []);
        foreach (var t in todos)
        {
            var who = Owner(t, names, known);
            var people = who.Length == 0 ? [] : People(who);
            if (people.Count == 0) { nobody.Tasks.Add(t); continue; }
            foreach (var p in people)
            {
                var g = named.FirstOrDefault(x => string.Equals(x.Name, p, StringComparison.OrdinalIgnoreCase));
                if (g is null) named.Add(g = new PersonTasks(p, Hue(p, names), []));
                g.Tasks.Add(t);
            }
        }
        if (nobody.Tasks.Count > 0) named.Add(nobody);
        return named;
    }

    static int Hue(string name, IReadOnlyDictionary<int, string> names)
    {
        foreach (var (n, v) in names) if (string.Equals(v, name, StringComparison.OrdinalIgnoreCase)) return (n - 1) % 5 + 1;
        if (name.StartsWith("Speaker ", StringComparison.OrdinalIgnoreCase) && int.TryParse(name[8..], out var k)) return (k - 1) % 5 + 1;
        var h = 0; foreach (var c in name) h = (h * 31 + c) & 0x7FFFFFFF;
        return h % 5 + 1;
    }

    public static string FirstName(string name) => name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? name;

    public static string Message(PersonTasks p, string meeting, DateTimeOffset when)
    {
        var b = new StringBuilder();
        b.Append(p.Unassigned ? "Hi everyone,\n\n" : $"Hi {FirstName(p.Name)},\n\n");
        b.Append(p.Unassigned ? "Here are the open action items" : "Here are your action items");
        b.Append($" from \"{meeting}\" ({when.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture)}):\n\n");
        foreach (var t in p.Tasks) b.Append("• ").Append(t.Text.Trim()).Append('\n');
        b.Append("\nThanks!");
        return b.ToString();
    }

    public static string Subject(string meeting) => $"Your action items from {meeting}";

    public static string All(List<PersonTasks> people, string meeting, DateTimeOffset when)
    {
        var b = new StringBuilder();
        b.Append($"Action items from \"{meeting}\" ({when.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture)})\n");
        foreach (var p in people)
        {
            b.Append('\n').Append(p.Unassigned ? Nobody : p.Name).Append('\n');
            foreach (var t in p.Tasks) b.Append("• ").Append(t.Text.Trim()).Append('\n');
        }
        return b.ToString().TrimEnd();
    }

    public static Contact? Find(IReadOnlyDictionary<string, Contact> contacts, string name) =>
        contacts.FirstOrDefault(kv => string.Equals(kv.Key.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase)).Value;
}

public static class Share
{
    static string E(string s) => Uri.EscapeDataString(s.Replace("\r\n", "\n"));

    public static string Gmail(string to, string subject, string body) =>
        $"https://mail.google.com/mail/?view=cm&fs=1&to={E(to)}&su={E(subject)}&body={E(body)}";

    public static string Outlook(string to, string subject, string body) =>
        $"https://outlook.office.com/mail/deeplink/compose?to={E(to)}&subject={E(subject)}&body={E(body)}";

    public static string MailTo(string to, string subject, string body) =>
        $"mailto:{Uri.EscapeDataString(to).Replace("%40", "@").Replace("%2C", ",")}?subject={E(subject)}&body={E(body)}";

    public static string Digits(string phone)
    {
        var d = new string(phone.Where(char.IsDigit).ToArray());
        return d.StartsWith("00", StringComparison.Ordinal) ? d[2..] : d;
    }

    public static string WhatsApp(string text, string phone = "") =>
        Digits(phone) is { Length: >= 7 } d ? $"https://wa.me/{d}?text={E(text)}" : $"https://wa.me/?text={E(text)}";

    public static bool LooksLikeEmail(string s)
    {
        var t = s.Trim();
        var at = t.IndexOf('@');
        return at > 0 && at < t.Length - 3 && t.IndexOf('.', at) > at + 1 && !t.Contains(' ');
    }
}

public sealed record EmailDraft(List<string> To, string Subject, string Body)
{
    public string Text => (Subject.Length > 0 ? $"Subject: {Subject}\n\n" : "") + Body;

    public const string Instruction =
        "You write clear, warm, professional emails. Reply with JSON only: {\"to\": [\"names of the people the email is for\"], \"subject\": \"short subject\", \"body\": \"the full email\"}.";

    public static string FromDictation(string dictation, string? context = null)
    {
        var b = new StringBuilder();
        b.Append("The user dictated what they want to say in an email. Speech is messy: it can repeat itself, change its mind, ");
        b.Append("or include filler words. Write the clean, ready-to-send email in English.\n");
        b.Append("- Keep every fact, name, date, time, number and request the user gave. Never invent any.\n");
        b.Append("- When the user changes their mind, use the final version.\n");
        b.Append("- Put the names of the people the email is addressed to in \"to\". Leave it empty if nobody is named.\n");
        b.Append("- The body starts with a greeting and ends with exactly one sign-off line, such as \"Best regards,\". Don't add a name placeholder.\n");
        b.Append("- Keep it as short as the content allows. Use short paragraphs or bullet points for lists.\n");
        if (!string.IsNullOrWhiteSpace(context)) b.Append("\nMeeting notes the user may refer to:\n").Append(context.Trim()).Append('\n');
        b.Append("\nDictation:\n").Append(dictation.Trim());
        return b.ToString();
    }

    public static string FollowUp(Session s)
    {
        var b = new StringBuilder();
        b.Append("Write a follow-up email to the people in this meeting, in English. Thank them briefly, summarise the decisions, ");
        b.Append("and list every action item with its owner and deadline. Use only what the notes say; never invent anything. ");
        b.Append("Put the names of the people mentioned as owners in \"to\". The body starts with a greeting and ends with \"Best regards,\".\n\n");
        b.Append("Meeting: ").Append(SessionStore.ShortTitle(s)).Append(" (").Append(s.StartedAt.ToLocalTime().ToString("d MMM yyyy", CultureInfo.InvariantCulture)).Append(")\n");
        b.Append(Context(s));
        return b.ToString();
    }

    public static string Context(Session s)
    {
        var n = s.Notes;
        if (n is null) return "";
        var names = SpeakerLabels.Names(s);
        var b = new StringBuilder();
        if (n.Summary.Length > 0) b.Append("Summary: ").Append(n.Summary).Append('\n');
        if (n.Conclusions.Count > 0) { b.Append("Decisions:\n"); foreach (var c in n.Conclusions) b.Append("- ").Append(c.Text).Append('\n'); }
        if (n.Todos.Count > 0)
        {
            b.Append("Action items:\n");
            foreach (var t in n.Todos)
            {
                var who = WhoDoesWhat.Owner(t, names, NotesEngine.KnownNames());
                b.Append("- ").Append(t.Text).Append(who.Length > 0 ? $" (owner: {who})" : "").Append('\n');
            }
        }
        foreach (var t in n.Topics) b.Append("Topic: ").Append(t.Title).Append(t.Summary.Length > 0 ? " — " + t.Summary : "").Append('\n');
        return b.ToString();
    }

    public static EmailDraft Parse(string raw)
    {
        var text = raw.Trim();
        var start = text.IndexOf('{');
        var end = text.LastIndexOf('}');
        if (start >= 0 && end > start)
        {
            try
            {
                if (JsonNode.Parse(text[start..(end + 1)]) is JsonObject o)
                {
                    var to = new List<string>();
                    switch (o["to"])
                    {
                        case JsonArray a: to.AddRange(a.Select(x => x?.ToString().Trim() ?? "").Where(x => x.Length > 0)); break;
                        case JsonValue v when v.ToString().Trim() is { Length: > 0 } one: to.AddRange(WhoDoesWhat.People(one)); break;
                    }
                    var subject = o["subject"]?.ToString().Trim() ?? "";
                    var body = (o["body"]?.ToString() ?? "").Replace("\r\n", "\n").Trim();
                    if (body.Length > 0) return new EmailDraft(to, subject, body);
                }
            }
            catch (System.Text.Json.JsonException) { }
        }
        return new EmailDraft([], "", text);
    }
}
