using System.Globalization;
using System.Text.Json;
using SufiChain.SufiPlatform.SufiForms.Enums;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Forms;

/// <summary>
/// Form-driven question walk for a SufiForms definition.
/// This is the form-driven mode of the chat question engine: one field at a time,
/// using <see cref="FormBranchNavigator"/>. A form with no rules stays linear.
/// </summary>
public static class FormChatIntakeWalker
{
    public const int MaxSteps = 64;

    /// <summary>
    /// Walks <paramref name="answers"/> in order. A remaining question means the visitor
    /// has not finished. Extra answers, a wrong field, or an unknown option are rejected.
    /// </summary>
    public static FormChatIntakeProgress Read(
        FormDefinition definition,
        IReadOnlyList<FormChatIntakeGiven> answers)
    {
        var given = answers ?? Array.Empty<FormChatIntakeGiven>();
        var state = new WalkState(given);
        Walk(definition, state, submission: false);
        if (state.AnswerIndex < given.Count)
        {
            throw Reject(given[state.AnswerIndex].FieldKey, "ExtraAnswer");
        }

        return state.ToProgress();
    }

    /// <summary>
    /// Decides which fields a one-shot submission must include.
    /// An omitted optional field is skipped. An omitted required field on the path is missing.
    /// Fields a branch skips are not required. A form with no rules still requires every required field.
    /// </summary>
    public static Dictionary<string, string?> ToTextValues(IReadOnlyDictionary<string, object?>? values)
    {
        var text = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        if (values == null)
        {
            return text;
        }

        foreach (var pair in values)
        {
            if (pair.Value == null)
            {
                continue;
            }

            text[pair.Key] = pair.Value switch
            {
                bool boolean => boolean ? "true" : "false",
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => pair.Value.ToString()
            };
        }

        return text;
    }

    public static FormChatIntakePath EvaluateSubmission(
        FormDefinition definition,
        IReadOnlyDictionary<string, string?> values)
    {
        var state = new WalkState(values ?? new Dictionary<string, string?>());
        Walk(definition, state, submission: true);
        return new FormChatIntakePath(state.Included, state.MissingRequiredField, state.Question == null && state.MissingRequiredField == null);
    }

    private static void Walk(FormDefinition definition, WalkState state, bool submission)
    {
        var nodes = BuildNodes(definition);
        if (nodes.Count == 0)
        {
            return;
        }

        string? cursor = nodes[0].Key;
        var guard = 0;
        while (!string.IsNullOrWhiteSpace(cursor))
        {
            if (++guard > MaxSteps || !state.Visited.Add(cursor))
            {
                throw new BusinessException(SufiFormsErrorCodes.FormBranchRuleInvalid)
                    .WithData("reason", "Cycle")
                    .WithData("key", cursor);
            }

            var node = Find(nodes, cursor);
            if (node == null)
            {
                throw new BusinessException(SufiFormsErrorCodes.FormBranchRuleInvalid)
                    .WithData("reason", "UnknownTarget")
                    .WithData("key", cursor);
            }

            if (node.Page != null)
            {
                cursor = AdvancePage(nodes, node, state.History);
                continue;
            }

            var field = node.Field!;
            if (!ShownBeforeAnswer(field.BranchRules, state.History, field.Name))
            {
                cursor = LinearNext(nodes, node.Key);
                continue;
            }

            if (!TryTakeAnswer(field, state, submission, out var answer))
            {
                state.Question = ToQuestion(field);
                if (submission && field.IsRequired)
                {
                    state.MissingRequiredField = field.Name;
                    state.Question = null;
                }

                return;
            }

            var branchAnswer = new FormBranchAnswer(
                field.Name,
                answer.Text,
                answer.SelectedOptionKey,
                answer.IsCustomAnswer);
            var earlier = state.History.ToList();
            var decision = FormBranchNavigator.Resolve(field.BranchRules, branchAnswer, earlier);
            var skipped = decision is { Action: FormBranchAction.Skip };
            if (!skipped)
            {
                state.Included.Add(new FormChatIntakeStoredAnswer(field.Name, StoredText(answer)));
            }

            state.History.Add(branchAnswer);
            cursor = NextKey(nodes, node.Key, decision);
        }
    }

    private static bool TryTakeAnswer(FormField field, WalkState state, bool submission, out FormChatIntakeGiven answer)
    {
        if (!submission)
        {
            if (state.AnswerIndex >= state.Answers.Count)
            {
                answer = null!;
                return false;
            }

            answer = state.Answers[state.AnswerIndex];
            state.AnswerIndex++;
            if (!string.Equals(answer.FieldKey, field.Name, StringComparison.OrdinalIgnoreCase))
            {
                throw Reject(answer.FieldKey, "UnexpectedField");
            }

            EnsureChoice(field, answer);
            if (field.IsRequired && string.IsNullOrWhiteSpace(StoredText(answer)))
            {
                throw Reject(field.Name, "Required");
            }

            return true;
        }

        if (state.Values.TryGetValue(field.Name, out var text) && !string.IsNullOrWhiteSpace(text))
        {
            answer = new FormChatIntakeGiven(field.Name, text, text, false);
            return true;
        }

        if (field.IsRequired)
        {
            answer = null!;
            return false;
        }

        answer = new FormChatIntakeGiven(field.Name, null, null, false);
        return true;
    }

    private static void EnsureChoice(FormField field, FormChatIntakeGiven answer)
    {
        var options = ReadOptions(field.OptionsJson);
        if (options.Count == 0 || !IsSingleChoice(field.FieldType))
        {
            return;
        }

        if (answer.IsCustomAnswer)
        {
            throw Reject(field.Name, "CustomAnswerNotAllowed");
        }

        var selected = answer.SelectedOptionKey ?? answer.Text;
        if (string.IsNullOrWhiteSpace(selected))
        {
            return;
        }

        if (options.Any(option => string.Equals(option.Key, selected, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        throw Reject(field.Name, "UnknownOption");
    }

    private static string? AdvancePage(IReadOnlyList<IntakeNode> nodes, IntakeNode node, List<FormBranchAnswer> history)
    {
        var page = node.Page!;
        if (!ShownBeforeAnswer(page.BranchRules, history, page.Key))
        {
            return LinearNext(nodes, node.Key);
        }

        var decision = FormBranchNavigator.Resolve(
            page.BranchRules,
            new FormBranchAnswer(page.Key, null, null, false),
            history);
        return NextKey(nodes, node.Key, decision);
    }

    /// <summary>
    /// Rules that need the current answer wait. FieldEquals and Always can hide a field
    /// before it is asked. An answer-dependent rule earlier in the list means the field is asked.
    /// </summary>
    private static bool ShownBeforeAnswer(
        IEnumerable<IFormBranchRule> rules,
        IReadOnlyList<FormBranchAnswer> history,
        string key)
    {
        var current = new FormBranchAnswer(key, null, null, false);
        foreach (var rule in rules.OrderBy(item => item.SortOrder).ThenBy(item => item.Id))
        {
            switch (rule.ConditionKind)
            {
                case FormBranchConditionKind.OptionEquals:
                case FormBranchConditionKind.AnswerEquals:
                case FormBranchConditionKind.AnswerContains:
                case FormBranchConditionKind.CustomAnswer:
                    return true;
                case FormBranchConditionKind.Always:
                    return rule.Action != FormBranchAction.Skip;
                case FormBranchConditionKind.FieldEquals:
                    var decision = FormBranchNavigator.Resolve(new[] { rule }, current, history);
                    if (decision != null)
                    {
                        return decision.Value.Action != FormBranchAction.Skip;
                    }

                    break;
            }
        }

        return true;
    }

    private static string? NextKey(IReadOnlyList<IntakeNode> nodes, string currentKey, FormBranchDecision? decision)
    {
        if (decision is { Action: FormBranchAction.Next })
        {
            return decision.Value.TargetKey;
        }

        return LinearNext(nodes, currentKey);
    }

    private static string? LinearNext(IReadOnlyList<IntakeNode> nodes, string currentKey)
    {
        var index = -1;
        for (var i = 0; i < nodes.Count; i++)
        {
            if (string.Equals(nodes[i].Key, currentKey, StringComparison.OrdinalIgnoreCase))
            {
                index = i;
                break;
            }
        }

        if (index < 0 || index + 1 >= nodes.Count)
        {
            return null;
        }

        return nodes[index + 1].Key;
    }

    private static IntakeNode? Find(IReadOnlyList<IntakeNode> nodes, string key)
    {
        foreach (var node in nodes)
        {
            if (string.Equals(node.Key, key, StringComparison.OrdinalIgnoreCase))
            {
                return node;
            }
        }

        return null;
    }

    private static List<IntakeNode> BuildNodes(FormDefinition definition)
    {
        var nodes = new List<IntakeNode>();
        foreach (var field in definition.Fields)
        {
            if (IsLayout(field.FieldType))
            {
                continue;
            }

            nodes.Add(new IntakeNode(field.DisplayOrder, field.Name, field, null));
        }

        foreach (var page in definition.Pages)
        {
            nodes.Add(new IntakeNode(page.DisplayOrder, page.Key, null, page));
        }

        nodes.Sort(static (left, right) =>
        {
            var byOrder = left.Order.CompareTo(right.Order);
            if (byOrder != 0)
            {
                return byOrder;
            }

            var byKind = (left.Field == null).CompareTo(right.Field == null);
            return byKind != 0
                ? byKind
                : string.Compare(left.Key, right.Key, StringComparison.OrdinalIgnoreCase);
        });
        return nodes;
    }

    private static FormChatIntakeQuestion ToQuestion(FormField field)
    {
        var options = ReadOptions(field.OptionsJson);
        var choice = options.Count > 0 && IsSingleChoice(field.FieldType);
        return new FormChatIntakeQuestion(
            field.Name,
            field.DisplayName,
            field.IsRequired,
            !choice,
            choice ? options : Array.Empty<FormChatIntakeOption>());
    }

    private static bool IsSingleChoice(FormFieldType type) => type is
        FormFieldType.Select or FormFieldType.Radio or FormFieldType.Autocomplete
        or FormFieldType.Status or FormFieldType.Priority or FormFieldType.Likert;

    private static IReadOnlyList<FormChatIntakeOption> ReadOptions(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<FormChatIntakeOption>();
        }

        try
        {
            using var document = JsonDocument.Parse(json);
            if (!document.RootElement.TryGetProperty("options", out var options) ||
                options.ValueKind != JsonValueKind.Array)
            {
                return Array.Empty<FormChatIntakeOption>();
            }

            var list = new List<FormChatIntakeOption>();
            foreach (var item in options.EnumerateArray())
            {
                var key = item.TryGetProperty("key", out var keyElement) ? keyElement.GetString() : null;
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                var label = item.TryGetProperty("label", out var labelElement) ? labelElement.GetString() : null;
                list.Add(new FormChatIntakeOption(key.Trim(), string.IsNullOrWhiteSpace(label) ? key.Trim() : label.Trim()));
            }

            return list;
        }
        catch (JsonException)
        {
            return Array.Empty<FormChatIntakeOption>();
        }
    }

    private static string? StoredText(FormChatIntakeGiven answer)
    {
        var selected = answer.SelectedOptionKey?.Trim();
        if (!string.IsNullOrWhiteSpace(selected))
        {
            return selected;
        }

        var text = answer.Text?.Trim();
        return string.IsNullOrWhiteSpace(text) ? null : text;
    }

    private static bool IsLayout(FormFieldType type) => type switch
    {
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
            or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns => true,
        _ => false
    };

    private static Volo.Abp.BusinessException Reject(string? field, string reason)
    {
        // WithData returns the ABP base type. The Sufi exception is that base type.
        return new BusinessException(SufiFormsErrorCodes.FormChatIntakeAnswerRejected)
            .WithData("field", field ?? string.Empty)
            .WithData("reason", reason);
    }

    private sealed class WalkState
    {
        public WalkState(IReadOnlyList<FormChatIntakeGiven> answers)
        {
            Answers = answers;
            Values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        }

        public WalkState(IReadOnlyDictionary<string, string?> values)
        {
            Answers = Array.Empty<FormChatIntakeGiven>();
            Values = values;
        }

        public IReadOnlyList<FormChatIntakeGiven> Answers { get; }

        public IReadOnlyDictionary<string, string?> Values { get; }

        public int AnswerIndex { get; set; }

        public HashSet<string> Visited { get; } = new(StringComparer.OrdinalIgnoreCase);

        public List<FormBranchAnswer> History { get; } = new();

        public List<FormChatIntakeStoredAnswer> Included { get; } = new();

        public FormChatIntakeQuestion? Question { get; set; }

        public string? MissingRequiredField { get; set; }

        public FormChatIntakeProgress ToProgress() =>
            new(Question == null, Question, Included);
    }

    private sealed class IntakeNode
    {
        public IntakeNode(int order, string key, FormField? field, FormPage? page)
        {
            Order = order;
            Key = key;
            Field = field;
            Page = page;
        }

        public int Order { get; }

        public string Key { get; }

        public FormField? Field { get; }

        public FormPage? Page { get; }
    }
}

public sealed class FormChatIntakeGiven
{
    public FormChatIntakeGiven(string fieldKey, string? text, string? selectedOptionKey, bool isCustomAnswer)
    {
        FieldKey = fieldKey;
        Text = text;
        SelectedOptionKey = selectedOptionKey;
        IsCustomAnswer = isCustomAnswer;
    }

    public string FieldKey { get; }

    public string? Text { get; }

    public string? SelectedOptionKey { get; }

    public bool IsCustomAnswer { get; }
}

public sealed class FormChatIntakeOption
{
    public FormChatIntakeOption(string key, string label)
    {
        Key = key;
        Label = label;
    }

    public string Key { get; }

    public string Label { get; }
}

public sealed class FormChatIntakeQuestion
{
    public FormChatIntakeQuestion(
        string fieldKey,
        string prompt,
        bool isRequired,
        bool allowCustomAnswer,
        IReadOnlyList<FormChatIntakeOption> options)
    {
        FieldKey = fieldKey;
        Prompt = prompt;
        IsRequired = isRequired;
        AllowCustomAnswer = allowCustomAnswer;
        Options = options;
    }

    public string FieldKey { get; }

    public string Prompt { get; }

    public bool IsRequired { get; }

    public bool AllowCustomAnswer { get; }

    public IReadOnlyList<FormChatIntakeOption> Options { get; }
}

public sealed class FormChatIntakeStoredAnswer
{
    public FormChatIntakeStoredAnswer(string fieldKey, string? text)
    {
        FieldKey = fieldKey;
        Text = text;
    }

    public string FieldKey { get; }

    public string? Text { get; }
}

public sealed class FormChatIntakeProgress
{
    public FormChatIntakeProgress(
        bool isComplete,
        FormChatIntakeQuestion? question,
        IReadOnlyList<FormChatIntakeStoredAnswer> answers)
    {
        IsComplete = isComplete;
        Question = question;
        Answers = answers;
    }

    public bool IsComplete { get; }

    public FormChatIntakeQuestion? Question { get; }

    public IReadOnlyList<FormChatIntakeStoredAnswer> Answers { get; }
}

public sealed class FormChatIntakePath
{
    public FormChatIntakePath(
        IReadOnlyList<FormChatIntakeStoredAnswer> included,
        string? missingRequiredField,
        bool isComplete)
    {
        Included = included;
        MissingRequiredField = missingRequiredField;
        IsComplete = isComplete;
        IncludedFieldNames = new HashSet<string>(included.Select(item => item.FieldKey), StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<FormChatIntakeStoredAnswer> Included { get; }

    public IReadOnlySet<string> IncludedFieldNames { get; }

    public string? MissingRequiredField { get; }

    public bool IsComplete { get; }
}
