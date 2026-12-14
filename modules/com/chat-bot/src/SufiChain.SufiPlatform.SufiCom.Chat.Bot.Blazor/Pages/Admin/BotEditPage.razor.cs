using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Bot.Features;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Bot.Blazor.Pages.Admin;

public partial class BotEditPage
{
    [Inject]
    protected IBotDefinitionAppService Bots { get; set; } = default!;

    [Inject]
    protected NavigationManager Navigation { get; set; } = default!;

    [Inject]
    protected IFeatureChecker FeatureChecker { get; set; } = default!;

    [Parameter]
    public Guid BotId { get; set; }

    private UpdateBotDefinitionInput? _model;
    private bool _savedEnabled;
    private bool _aiReplies;

    protected override async Task OnParametersSetAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            _aiReplies = await FeatureChecker.IsEnabledAsync(ChatBotFeatures.AiReplies);
            Apply(await Bots.GetAsync(BotId));
        }, "bot-edit");
    }

    protected Task OnHandoffChanged(BotHandoffMode mode)
    {
        if (_model != null)
        {
            _model.HandoffMode = mode;
        }

        return Task.CompletedTask;
    }

    protected async Task SaveAsync()
    {
        if (_model == null)
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            _model.IsEnabled = _savedEnabled;
            Apply(await Bots.UpdateAsync(BotId, _model));
            await Message.SuccessAsync(L["Bot:Saved"]);
        }, "bot-save");
    }

    protected async Task ToggleAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            var updated = _savedEnabled
                ? await Bots.DisableAsync(BotId)
                : await Bots.EnableAsync(BotId);
            Apply(updated);
            await Message.SuccessAsync(L["Bot:Saved"]);
        }, "bot-toggle");
    }

    private void Apply(BotDefinitionDto bot)
    {
        _savedEnabled = bot.IsEnabled;
        _model = new UpdateBotDefinitionInput
        {
            Name = bot.Name,
            Slug = bot.Slug,
            WelcomeMessage = bot.WelcomeMessage,
            CompletionMessage = bot.CompletionMessage,
            DefaultConversationKind = bot.DefaultConversationKind,
            DefaultAccessMode = bot.DefaultAccessMode,
            PromptTemplateName = bot.PromptTemplateName,
            PromptVariablesJson = bot.PromptVariablesJson,
            AiWorkspaceName = bot.AiWorkspaceName,
            AiEnabled = bot.AiEnabled,
            HandoffMode = bot.HandoffMode,
            IsEnabled = bot.IsEnabled
        };
    }

    protected async Task DeleteAsync()
    {
        await ExecuteWithLoadingAsync(async () =>
        {
            await Bots.DeleteAsync(BotId);
            Navigation.NavigateTo("/panel/admin/communications/chat-bot/bots");
        }, "bot-delete");
    }

    protected void Back() => Navigation.NavigateTo("/panel/admin/communications/chat-bot/bots");
}
