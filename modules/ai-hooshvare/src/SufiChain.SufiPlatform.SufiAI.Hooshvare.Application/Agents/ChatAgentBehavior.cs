using System.Linq;
using System.Text;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;

namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;

/// <summary>
/// The session a tool call is serving. The orchestrator sets it for the turn.
/// </summary>
public static class HooshvareToolSession
{
    private static readonly AsyncLocal<Guid?> Current = new();
    private static readonly AsyncLocal<HashSet<string>?> Invoked = new();

    private static readonly AsyncLocal<string?> CurrentUserText = new();
    private static readonly AsyncLocal<Guid?> CurrentAgent = new();
    private static readonly AsyncLocal<string?> CurrentAgentKey = new();
    private static readonly AsyncLocal<Guid?> CmsPage = new();

    private static readonly AsyncLocal<string?> PendingConfirm = new();
    private static readonly AsyncLocal<bool> WritesGranted = new();

    public static Guid? SessionId
    {
        get => Current.Value;
        set => Current.Value = value;
    }

    public static string? PendingConfirmation => PendingConfirm.Value;

    public static bool WritesGrantedNow => WritesGranted.Value;

    public static void GrantWrites()
    {
        WritesGranted.Value = true;
    }

    public static void NoteNeedsConfirmation(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || PendingConfirm.Value != null)
        {
            return;
        }

        PendingConfirm.Value = name.Trim();
    }

    public static string? TakePendingConfirmation()
    {
        var value = PendingConfirm.Value;
        PendingConfirm.Value = null;
        return value;
    }

    public static string? UserText
    {
        get => CurrentUserText.Value;
        set => CurrentUserText.Value = value;
    }

    public static Guid? AgentProfileId
    {
        get => CurrentAgent.Value;
        set => CurrentAgent.Value = value;
    }

    public static string? AgentKey
    {
        get => CurrentAgentKey.Value;
        set => CurrentAgentKey.Value = value;
    }

    public static bool IsTracing => Invoked.Value != null;

    public static void BeginToolTrace()
    {
        Invoked.Value = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        PendingConfirm.Value = null;
        WritesGranted.Value = false;
    }

    public static Guid? CmsPageId
    {
        get => CmsPage.Value;
        private set => CmsPage.Value = value;
    }

    public static void ClearToolTrace()
    {
        Invoked.Value = null;
        CmsPage.Value = null;
        PendingConfirm.Value = null;
        WritesGranted.Value = false;
    }

    public static void NoteCmsWrite(string? toolName, string? resultText, Guid? argumentPageId)
    {
        if (!ChatAgentBehavior.IsCmsWrite(toolName))
        {
            return;
        }

        var pageId = argumentPageId ?? ChatAgentBehavior.PageIdFrom(resultText);
        if (pageId is Guid id && id != Guid.Empty)
        {
            CmsPage.Value = id;
        }
    }

    public static void NoteInvokedTool(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name))
        {
            Invoked.Value?.Add(name.Trim());
        }
    }

    public static bool Ran(string name)
    {
        return Invoked.Value != null
            && Invoked.Value.Contains(name);
    }

    public static bool RanAny()
    {
        return Invoked.Value is { Count: > 0 };
    }
}

public static class ChatAgentBehavior
{
    public static string Preamble(string culture, string standingInstructions, IEnumerable<string> skills)
    {
        var skillText = string.Join(Environment.NewLine, skills.Where(skill => !string.IsNullOrWhiteSpace(skill)));
        return
            "You are the user's agent. Reply in their language (" + culture + "). " +
            "Do the work they describe. Do not ask them to name a module, a hooshvare, a ticket type, a pipeline, or a project. " +
            "If the workspace has one support desk, one company, or one pipeline, use it. " +
            "Before you create a person, a job, a page, or a payment, search by the name, phone, or reference they used. Do not save the same real thing twice. " +
            "When one sentence asks for more than one kind of work, do each part. Do not drop the rest to ask which one. " +
            "Button labels are never module names. " +
            "Save a customer, a job, a draft, a folder, a form, or a calendar event they asked for without an extra confirm. " +
            "Before money moves, before something becomes public, before a delete or a deactivation, and before a message they said to hold, call chat.ask_with_buttons and wait. " +
            "A send they explicitly ordered in this request may go out. Do not add a language, a page, or a message they did not ask for. " +
            "Paid or unpaid is a finance record. A form submission is not a new customer until they click yes. " +
            "When you need a decision or a missing detail, call chat.ask_with_buttons once with two to four short labels in their words, separated by |. Do not ask that as a sentence. " +
            "Do not say work was saved, moved, or scheduled unless that tool ran in this turn. " +
            "You cannot move a ticket between board columns, and helpdesk budgets are not a tool. Say that plainly, and still do the rest of the sentence. " +
            "You are already this agent. Do not call agent.create unless they asked for a new agent. " +
            (string.IsNullOrWhiteSpace(standingInstructions) ? string.Empty : "Standing instructions: " + standingInstructions.Trim() + Environment.NewLine) +
            (string.IsNullOrWhiteSpace(skillText)
                ? string.Empty
                : "Skills, name and when to use. Call agent.read_skill with the name to read the steps:" + Environment.NewLine + skillText);
    }

    public const string ChooseOneKey = "Hooshvare:AgentChooseOne";
    public const string DeclinedKey = "Hooshvare:AgentDeclined";
    public const string ReviewKey = "Hooshvare:AgentReview";
    public const string PageNotCreatedKey = "Hooshvare:AgentPageNotCreated";
    public const string ScheduleNotSavedKey = "Hooshvare:AgentScheduleNotSaved";
    public const string PageListNotReadKey = "Hooshvare:AgentPageListNotRead";
    public const string CardNotMovedKey = "Hooshvare:AgentCardNotMoved";
    public const string BudgetNotChangedKey = "Hooshvare:AgentBudgetNotChanged";
    public const string AskBoardKey = "Hooshvare:AgentAskBoard";
    public const string AskTicketKey = "Hooshvare:AgentAskTicket";
    public const string AskStuckKey = "Hooshvare:AgentAskStuck";
    public const string AskCalendarKey = "Hooshvare:AgentAskCalendar";
    public const string AskRoutineKey = "Hooshvare:AgentAskRoutine";

    public const string ChoiceRetryInstruction =
        " The last reply asked in a sentence. Call chat.ask_with_buttons once now. Two to four short labels in their words, separated by |. No prose question.";

    public const string ConfirmActionKey = "Hooshvare:AgentConfirmAction";

    public const string ToolFinishedKey = "Hooshvare:AgentToolFinished";

    public static bool IsPlainReply(string? text)
    {
        var value = (text ?? string.Empty).Trim();
        if (value.Length is 0 or > 120)
        {
            return false;
        }

        var lower = value.ToLowerInvariant();
        if (lower is "ok" or "okay" or "reply ok" or "reply okay" or "say ok" or "say okay")
        {
            return true;
        }

        if ((lower.StartsWith("reply ", StringComparison.Ordinal) || lower.StartsWith("say ", StringComparison.Ordinal))
            && !MentionsWork(lower))
        {
            return true;
        }

        return value.StartsWith("بگو ", StringComparison.Ordinal)
            || value.StartsWith("جواب بده", StringComparison.Ordinal)
            || value.StartsWith("فقط جواب", StringComparison.Ordinal);
    }

    public static List<HooshvareChatMessageDto> WithoutRepeatedUserTail(
        IReadOnlyList<HooshvareChatMessageDto>? history,
        string? currentText)
    {
        var items = history?.ToList() ?? new List<HooshvareChatMessageDto>();
        if (items.Count == 0 || string.IsNullOrWhiteSpace(currentText))
        {
            return items;
        }

        var last = items[^1];
        if (string.Equals(last.Role, "user", StringComparison.OrdinalIgnoreCase)
            && string.Equals((last.Content ?? string.Empty).Trim(), currentText.Trim(), StringComparison.Ordinal))
        {
            items.RemoveAt(items.Count - 1);
        }

        return items;
    }

    public static bool HostMinimumPauses(string? toolName)
    {
        if (string.IsNullOrWhiteSpace(toolName)
            || toolName.Equals("chat.ask_with_buttons", StringComparison.OrdinalIgnoreCase)
            || toolName.Equals("forms.ask_user", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var decision = AgentToolGate.Evaluate(
            AgentAccessLevel.Full,
            McpToolClassification.DescribeKnown(toolName),
            AgentToolApprovalList.WithHostMinimum(),
            new HashSet<string>(StringComparer.Ordinal),
            new HashSet<string>(StringComparer.Ordinal),
            maxDistinctToolCalls: null);
        return decision.Kind == AgentToolDecisionKind.PausedForApproval;
    }

    private static bool MentionsWork(string lower)
    {
        return lower.Contains("ticket", StringComparison.Ordinal)
            || lower.Contains("create", StringComparison.Ordinal)
            || lower.Contains("calendar", StringComparison.Ordinal)
            || lower.Contains("publish", StringComparison.Ordinal)
            || lower.Contains("delete", StringComparison.Ordinal);
    }

    public static bool NeedsChoiceButtons(string? userText, string? assistantText)
    {
        return !AsksToCreateAgent(userText)
            && !AsksToMoveCard(userText)
            && !AsksToChangeBudget(userText)
            && (LooksLikeMenu(assistantText) || LooksLikeQuestion(assistantText));
    }

    public static IReadOnlyList<string> DecisionAskLabels(string? area)
    {
        return area switch
        {
            "support" => [AskBoardKey, AskTicketKey, AskStuckKey],
            "calendar" or "routine" => [AskCalendarKey, AskRoutineKey],
            _ => []
        };
    }

    public static IReadOnlyList<string> ToolsForArea(IReadOnlyList<string> toolNames, string? area)
    {
        if (string.IsNullOrWhiteSpace(area))
        {
            return toolNames;
        }

        bool Match(string name) => area switch
        {
            "support" => name.StartsWith("helpdesk.", StringComparison.OrdinalIgnoreCase),
            "calendar" => name.StartsWith("calendar.", StringComparison.OrdinalIgnoreCase),
            "routine" => name.Equals("agent.save_routine", StringComparison.OrdinalIgnoreCase)
                || name.Equals("agent.pause_routine", StringComparison.OrdinalIgnoreCase),
            "conversation" => name.StartsWith("chat.", StringComparison.OrdinalIgnoreCase),
            _ => false
        };

        var selected = toolNames.Where(Match).ToList();
        var buttons = toolNames.FirstOrDefault(name => name.Equals("chat.ask_with_buttons", StringComparison.OrdinalIgnoreCase));
        if (buttons != null && selected.All(name => !name.Equals(buttons, StringComparison.OrdinalIgnoreCase)))
        {
            selected.Add(buttons);
        }

        return selected.Count == 0 ? toolNames : selected;
    }

    public static bool AsksToMoveCard(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var lower = text.ToLowerInvariant();
        var move = text.Contains("جابجا", StringComparison.Ordinal)
            || text.Contains("جابه‌جا", StringComparison.Ordinal)
            || text.Contains("منتقل", StringComparison.Ordinal)
            || lower.Contains("move the ticket", StringComparison.Ordinal)
            || lower.Contains("move the card", StringComparison.Ordinal)
            || lower.Contains("move ticket", StringComparison.Ordinal);
        var column = text.Contains("ستون", StringComparison.Ordinal)
            || lower.Contains("column", StringComparison.Ordinal)
            || lower.Contains("kanban", StringComparison.Ordinal);
        return move || (column && (text.Contains("ببر", StringComparison.Ordinal) || lower.Contains("move", StringComparison.Ordinal)));
    }

    public static bool AsksToChangeBudget(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var lower = text.ToLowerInvariant();
        var budget = text.Contains("بودجه", StringComparison.Ordinal) || lower.Contains("budget", StringComparison.Ordinal);
        var change = text.Contains("تغییر", StringComparison.Ordinal)
            || text.Contains("عوض", StringComparison.Ordinal)
            || text.Contains("کم کن", StringComparison.Ordinal)
            || text.Contains("زیاد", StringComparison.Ordinal)
            || lower.Contains("change", StringComparison.Ordinal)
            || lower.Contains("update", StringComparison.Ordinal)
            || lower.Contains("set ", StringComparison.Ordinal);
        return budget && change;
    }

    public static bool AsksToCreateAgent(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var lower = text.ToLowerInvariant();
        return text.Contains("عامل جدید", StringComparison.Ordinal)
            || text.Contains("عامل بساز", StringComparison.Ordinal)
            || lower.Contains("new agent", StringComparison.Ordinal)
            || lower.Contains("create an agent", StringComparison.Ordinal)
            || lower.Contains("create a new agent", StringComparison.Ordinal);
    }

    public static bool LooksLikeQuestion(string? text)
    {
        return !string.IsNullOrWhiteSpace(text)
            && (text.Contains('؟', StringComparison.Ordinal) || text.Contains('?', StringComparison.Ordinal));
    }

    public static string WithoutFollowUpQuestion(string? text)
    {
        var sentences = SplitSentences(text);
        var kept = sentences.Where(sentence => !LooksLikeQuestion(sentence)).ToList();
        return kept.Count == 0 || kept.Count == sentences.Count
            ? text ?? string.Empty
            : string.Join(' ', kept).Trim();
    }

    public static bool SaysDaily(string? text)
    {
        var value = text ?? string.Empty;
        return value.Contains("هر روز", StringComparison.Ordinal)
            || value.Contains("روزانه", StringComparison.Ordinal)
            || value.Contains("every day", StringComparison.OrdinalIgnoreCase);
    }

    public static (int Hour, int Minute)? ClockFromText(string? text)
    {
        var value = text ?? string.Empty;
        var marker = value.IndexOf("ساعت", StringComparison.Ordinal);
        var start = marker >= 0 ? marker + "ساعت".Length : value.IndexOf(" at ", StringComparison.OrdinalIgnoreCase);
        if (start < 0)
        {
            return null;
        }

        if (marker < 0)
        {
            start += " at ".Length;
        }

        var digits = new StringBuilder();
        for (var index = start; index < value.Length && digits.Length < 2; index++)
        {
            if (char.IsWhiteSpace(value[index]))
            {
                if (digits.Length == 0)
                {
                    continue;
                }

                break;
            }

            var digit = PersianDigit(value[index]);
            if (digit == null)
            {
                if (digits.Length == 0)
                {
                    continue;
                }

                break;
            }

            digits.Append(digit.Value);
        }

        if (!int.TryParse(digits.ToString(), out var hour) || hour is < 0 or > 23)
        {
            return null;
        }

        if (hour < 12 && value.Contains("عصر", StringComparison.Ordinal))
        {
            hour += 12;
        }

        return (hour, 0);
    }

    public static IReadOnlyList<string> MenuLabels(string? text)
    {
        var labels = new List<string>();
        foreach (var raw in (text ?? string.Empty).Split('\n'))
        {
            var line = raw.Trim();
            string? body = null;
            if (line.StartsWith("- ", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal))
            {
                body = line[2..].Trim();
            }
            else if (LooksNumbered(line))
            {
                body = line[(line.IndexOf('.') + 1)..].Trim();
            }

            if (string.IsNullOrWhiteSpace(body))
            {
                continue;
            }

            var colon = body.IndexOfAny([':', '：']);
            var label = (colon > 0 ? body[..colon] : body).Trim();
            if (label.Length > 80)
            {
                label = label[..80].Trim();
            }

            if (label.Length > 0)
            {
                labels.Add(label);
            }

            if (labels.Count == 6)
            {
                break;
            }
        }

        return labels;
    }

    public static IReadOnlyList<string> ChoiceLabels(string? text)
    {
        var menu = MenuLabels(text);
        if (menu.Count >= 2)
        {
            return menu;
        }

        var source = SplitSentences(text).LastOrDefault(LooksLikeQuestion) ?? text ?? string.Empty;
        var parts = source
            .Split(['|', '،', ',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .SelectMany(part => part.Split(" یا ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(CleanLabel)
            .Where(label => label.Length is > 0 and <= 40)
            .Distinct(StringComparer.Ordinal)
            .Take(6)
            .ToList();
        return parts.Count >= 2 ? parts : menu;
    }

    public static string WithoutMenu(string? text)
    {
        var kept = new List<string>();
        foreach (var raw in (text ?? string.Empty).Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("- ", StringComparison.Ordinal)
                || line.StartsWith("* ", StringComparison.Ordinal)
                || LooksNumbered(line))
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(raw))
            {
                kept.Add(raw.Trim());
            }
        }

        return string.Join('\n', kept).Trim();
    }

    public static bool LooksLikeMenu(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var bullets = 0;
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.TrimStart();
            if (trimmed.StartsWith("- ", StringComparison.Ordinal)
                || trimmed.StartsWith("* ", StringComparison.Ordinal)
                || LooksNumbered(trimmed))
            {
                bullets++;
            }
        }

        return bullets >= 2 && (text.Contains('?', StringComparison.Ordinal) || text.Contains('؟', StringComparison.Ordinal));
    }

    public static bool IsCmsWrite(string? toolName)
    {
        return toolName is "cms.save_page_draft"
            or "cms.insert_section"
            or "cms.patch_page_section"
            or "cms.save_translation_draft"
            or "cms.seo.save_draft_meta";
    }

    public static bool CmsWriteRan()
    {
        return HooshvareToolSession.Ran("cms.save_page_draft")
            || HooshvareToolSession.Ran("cms.insert_section")
            || HooshvareToolSession.Ran("cms.patch_page_section")
            || HooshvareToolSession.Ran("cms.save_translation_draft")
            || HooshvareToolSession.Ran("cms.seo.save_draft_meta");
    }

    public static Guid? PageIdFrom(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var match = System.Text.RegularExpressions.Regex.Match(
            text,
            "pageId[\"\\s:=]+([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        return match.Success && Guid.TryParse(match.Groups[1].Value, out var id) && id != Guid.Empty
            ? id
            : null;
    }

    public static string ReviewPath(Guid pageId) => "/panel/cms/pages/" + pageId.ToString("D");

    public static string WithReviewLink(string? message, Guid? pageId, string? reviewLabel)
    {
        var body = message ?? string.Empty;
        if (pageId is not Guid id || id == Guid.Empty)
        {
            return body;
        }

        var path = ReviewPath(id);
        if (body.Contains(path, StringComparison.OrdinalIgnoreCase))
        {
            return body;
        }

        var label = string.IsNullOrWhiteSpace(reviewLabel) ? "Review:" : reviewLabel.Trim();
        var note = label + " " + path;
        return string.IsNullOrWhiteSpace(body) ? note : body.TrimEnd() + Environment.NewLine + note;
    }

    private static bool LooksNumbered(string trimmed)
    {
        var dot = trimmed.IndexOf('.');
        return dot > 0
            && dot <= 2
            && trimmed[..dot].All(char.IsDigit)
            && trimmed.Length > dot + 1
            && trimmed[dot + 1] == ' ';
    }

    private static List<string> SplitSentences(string? text)
    {
        var sentences = new List<string>();
        var current = new StringBuilder();
        foreach (var character in text ?? string.Empty)
        {
            current.Append(character);
            if (character is '.' or '!' or '؟' or '?' or '\n')
            {
                var sentence = current.ToString().Trim();
                if (sentence.Length > 0)
                {
                    sentences.Add(sentence);
                }

                current.Clear();
            }
        }

        var tail = current.ToString().Trim();
        if (tail.Length > 0)
        {
            sentences.Add(tail);
        }

        return sentences;
    }

    private static char? PersianDigit(char character)
    {
        if (character is >= '0' and <= '9')
        {
            return character;
        }

        const string persian = "۰۱۲۳۴۵۶۷۸۹";
        var index = persian.IndexOf(character);
        return index >= 0 ? (char)('0' + index) : null;
    }

    private static string CleanLabel(string value)
    {
        var label = value.Trim().Trim('؟', '?', '.', '!', ':', '：', '"');
        foreach (var prefix in new[] { "آیا", "برای مثال", "مثلاً", "مثلا" })
        {
            if (label.StartsWith(prefix, StringComparison.Ordinal))
            {
                label = label[prefix.Length..].Trim().Trim(':').Trim();
            }
        }

        return label.Trim();
    }
}
