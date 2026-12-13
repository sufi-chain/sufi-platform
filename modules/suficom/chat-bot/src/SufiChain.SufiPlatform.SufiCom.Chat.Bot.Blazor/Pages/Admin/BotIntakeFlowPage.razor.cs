using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;

public partial class BotIntakeFlowPage
{
    [Inject]
    protected IBotIntakeFlowAppService Flows { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Parameter]
    public Guid BotId { get; set; }

    private readonly List<FlowStepEdit> _steps = new();
    private List<BotIntakeFlowDto> _versions = new();
    private List<BotIntakeStepInput> _storedSteps = new();
    private Guid? _flowId;
    private bool _published;
    private int _version;

    protected override async Task OnParametersSetAsync()
    {
        await ExecuteWithLoadingAsync(LoadAsync, "flow-load");
    }

    protected void Back() => Navigation.NavigateTo($"/panel/admin/communications/chat-bot/bots/{BotId}");

    protected void AddStep()
    {
        _steps.Add(new FlowStepEdit { Key = $"step-{_steps.Count + 1}", StepType = BotIntakeStepType.Text, AllowCustomAnswer = true });
    }

    protected Task OnTypeChanged(FlowStepEdit step, BotIntakeStepType type)
    {
        step.StepType = type;
        if (FlowStepEdit.AcceptsTypedAnswer(type))
        {
            step.AllowCustomAnswer = true;
        }

        return Task.CompletedTask;
    }

    protected Task SaveAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await EnsureDraftAsync();
        if (_flowId == null)
        {
            return;
        }

        var saved = await Flows.SaveStepsAsync(_flowId.Value, new SaveBotIntakeFlowStepsInput { Steps = ToInputs() });
        Apply(saved);
    }, "flow-save");

    protected Task PublishAsync() => ExecuteWithLoadingAsync(async () =>
    {
        await EnsureDraftAsync();
        if (_flowId == null)
        {
            return;
        }

        await Flows.SaveStepsAsync(_flowId.Value, new SaveBotIntakeFlowStepsInput { Steps = ToInputs() });
        Apply(await Flows.PublishAsync(_flowId.Value));
    }, "flow-publish");

    protected Task NewVersionAsync() => ExecuteWithLoadingAsync(async () =>
    {
        var created = await Flows.CreateAsync(new CreateBotIntakeFlowInput
        {
            BotDefinitionId = BotId,
            Steps = _storedSteps.ToList()
        });
        Apply(created);
    }, "flow-version");

    private async Task LoadAsync()
    {
        var list = await Flows.GetListByBotAsync(BotId);
        _versions = list.Items.ToList();
        var current = _versions.OrderByDescending(flow => flow.Version).FirstOrDefault();
        if (current == null)
        {
            _flowId = null;
            _published = false;
            _version = 0;
            _steps.Clear();
            _storedSteps = new List<BotIntakeStepInput>();
            return;
        }

        Apply(current);
    }

    private async Task EnsureDraftAsync()
    {
        if (_flowId != null && !_published)
        {
            return;
        }

        var created = await Flows.CreateAsync(new CreateBotIntakeFlowInput
        {
            BotDefinitionId = BotId,
            Steps = ToInputs()
        });
        Apply(created);
    }

    private void Apply(BotIntakeFlowDto flow)
    {
        _flowId = flow.Id;
        _published = flow.IsPublished;
        _version = flow.Version;
        _steps.Clear();
        var edits = flow.Steps.OrderBy(step => step.SortOrder).Select(FlowStepEdit.From).ToList();
        _steps.AddRange(edits);
        var order = 0;
        _storedSteps = edits.Select(step => step.ToInput(order++)).ToList();
    }

    protected Task OnVersionChanged(Guid id)
    {
        var match = _versions.FirstOrDefault(version => version.Id == id);
        if (match != null)
        {
            Apply(match);
        }

        return Task.CompletedTask;
    }

    protected string VersionLabel(BotIntakeFlowDto flow) =>
        L["Flow:VersionLabel", flow.Version, flow.IsPublished ? L["Flow:Published"] : L["Flow:Draft"]].Value;

    private List<BotIntakeStepInput> ToInputs()
    {
        var order = 0;
        return _steps.Select(step => step.ToInput(order++)).ToList();
    }

    public sealed class FlowStepEdit
    {
        public string Key { get; set; } = string.Empty;
        public string Prompt { get; set; } = string.Empty;
        public BotIntakeStepType StepType { get; set; }
        public bool AllowCustomAnswer { get; set; }
        public string? DefaultNextStepKey { get; set; }
        public string OptionsText { get; set; } = string.Empty;
        public string RulesText { get; set; } = string.Empty;

        public static bool AcceptsTypedAnswer(BotIntakeStepType stepType)
        {
            return stepType is BotIntakeStepType.Text or BotIntakeStepType.Email or BotIntakeStepType.Phone or BotIntakeStepType.FileUpload;
        }

        public static FlowStepEdit From(BotIntakeStepDto step)
        {
            return new FlowStepEdit
            {
                Key = step.Key,
                Prompt = step.Prompt,
                StepType = step.StepType,
                AllowCustomAnswer = step.AllowCustomAnswer || AcceptsTypedAnswer(step.StepType),
                DefaultNextStepKey = step.DefaultNextStepKey,
                OptionsText = string.Join('\n', step.Options.OrderBy(option => option.SortOrder).Select(option =>
                    string.IsNullOrWhiteSpace(option.NextStepKey)
                        ? $"{option.Value}|{option.Label}"
                        : $"{option.Value}|{option.Label}|{option.NextStepKey}")),
                RulesText = string.Join('\n', step.BranchRules.OrderBy(rule => rule.SortOrder).Select(rule =>
                    $"{rule.ConditionKind}|{rule.ConditionFieldKey}|{rule.ConditionValue}|{rule.NextStepKey}"))
            };
        }

        public BotIntakeStepInput ToInput(int sortOrder)
        {
            var options = OptionsText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select((line, index) =>
                {
                    var parts = line.Split('|');
                    return new BotIntakeStepOptionInput
                    {
                        SortOrder = index,
                        Value = parts[0],
                        Label = parts.Length > 1 ? parts[1] : parts[0],
                        NextStepKey = parts.Length > 2 ? NullIfEmpty(parts[2]) : null
                    };
                })
                .ToList();
            var rules = RulesText.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select((line, index) =>
                {
                    var parts = line.Split('|');
                    Enum.TryParse<BotBranchConditionKind>(parts[0], true, out var kind);
                    return new BotIntakeBranchRuleInput
                    {
                        SortOrder = index,
                        ConditionKind = kind,
                        ConditionFieldKey = parts.Length > 1 ? NullIfEmpty(parts[1]) : null,
                        ConditionValue = parts.Length > 2 ? NullIfEmpty(parts[2]) : null,
                        NextStepKey = parts.Length > 3 ? NullIfEmpty(parts[3]) : null
                    };
                })
                .ToList();
            return new BotIntakeStepInput
            {
                Key = Key.Trim(),
                Prompt = string.IsNullOrWhiteSpace(Prompt) ? Key : Prompt.Trim(),
                StepType = StepType,
                Presentation = BotPresentation.Both,
                SortOrder = sortOrder,
                AllowCustomAnswer = AllowCustomAnswer || AcceptsTypedAnswer(StepType),
                DefaultNextStepKey = NullIfEmpty(DefaultNextStepKey),
                Options = options,
                BranchRules = rules
            };
        }

        private static string? NullIfEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
