using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

public partial class ChatChannelTransferDialog : ChatComponentBase
{
    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public Guid SessionId { get; set; }

    [Parameter]
    public EventCallback<ChatSessionDto> Transferred { get; set; }

    protected IReadOnlyList<ChatInboxChannelDto> Channels { get; set; } = Array.Empty<ChatInboxChannelDto>();

    protected Guid? SelectedChannelId { get; set; }

    protected bool IsSaving { get; set; }

    protected override async Task OnParametersSetAsync()
    {
        if (Open && Channels.Count == 0)
        {
            await LoadChannelsAsync();
        }
    }

    protected virtual async Task LoadChannelsAsync()
    {
        try
        {
            Channels = await SessionAppService.GetTransferChannelsAsync();
            SelectedChannelId = Channels.FirstOrDefault()?.Id;
        }
        catch (Exception exception)
        {
            Channels = Array.Empty<ChatInboxChannelDto>();
            await HandleErrorAsync(exception);
        }
    }

    protected virtual void OnChannelChanged(Guid? value)
    {
        SelectedChannelId = value;
    }

    protected virtual async Task OnOpenChangedAsync(bool open)
    {
        if (open)
        {
            Channels = Array.Empty<ChatInboxChannelDto>();
            await LoadChannelsAsync();
        }

        await OpenChanged.InvokeAsync(open);
    }

    protected virtual async Task CloseAsync()
    {
        await OpenChanged.InvokeAsync(false);
    }

    protected virtual async Task TransferAsync()
    {
        if (SessionId == Guid.Empty || SelectedChannelId is not Guid channelId || channelId == Guid.Empty)
        {
            return;
        }

        IsSaving = true;
        try
        {
            var session = await SessionAppService.TransferToChannelAsync(SessionId, new TransferChatSessionInput
            {
                ChannelId = channelId
            });
            await Notify.SuccessAsync(L["TransferConversation:Done"]);
            await OpenChanged.InvokeAsync(false);
            await Transferred.InvokeAsync(session);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            IsSaving = false;
        }
    }

    protected virtual string ChannelLabel(ChatInboxChannelDto channel)
    {
        return string.IsNullOrWhiteSpace(channel.QueueName)
            ? channel.Name
            : $"{channel.Name} · {channel.QueueName}";
    }
}
