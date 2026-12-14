using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

[Authorize(ChatPermissions.Inbox.Operator)]
public partial class ChatOperatorInboxPage : ChatComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadSessions = "load-operator-inbox";
    }

    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    [Inject]
    protected IStringLocalizerFactory LocalizerFactory { get; set; } = default!;

    protected virtual string SessionTitle(ChatSessionListDto session) =>
        AssistantSessionTitle.Format(session, L, LocalizerFactory);

    private SbDataGrid<ChatSessionListDto>? _gridRef;
    protected int TotalCount { get; set; }
    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 20;
    protected Guid? ChannelFilter { get; set; }
    protected IReadOnlyList<ChatInboxChannelDto> ChannelOptions { get; set; } = Array.Empty<ChatInboxChannelDto>();
    protected bool IsTransferOpen { get; set; }
    protected Guid TransferSessionId { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);
        if (firstRender)
        {
            await LoadChannelOptionsAsync();
            await RefreshGridAsync();
        }
    }

    protected virtual async Task<SbDataResponse<ChatSessionListDto>> LoadSessionsDataAsync(SbDataRequest request)
    {
        var result = await SessionAppService.GetOperatorInboxAsync(new GetOperatorInboxInput
        {
            MaxResultCount = request.PageSize,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            ChannelId = ChannelFilter
        });
        TotalCount = (int)result.TotalCount;
        return new SbDataResponse<ChatSessionListDto>(result.Items, result.TotalCount);
    }

    protected virtual async Task LoadChannelOptionsAsync()
    {
        try
        {
            ChannelOptions = await SessionAppService.GetOperatorChannelsAsync();
        }
        catch (Exception exception)
        {
            ChannelOptions = Array.Empty<ChatInboxChannelDto>();
            await HandleErrorAsync(exception);
        }
    }

    protected virtual Task RefreshGridAsync()
    {
        return ExecuteWithLoadingAsync(
            () => _gridRef?.RefreshDataAsync() ?? Task.CompletedTask,
            LoadingKeys.LoadSessions);
    }

    protected virtual Task RefreshAsync()
    {
        PageIndex = 0;
        return RefreshGridAsync();
    }

    protected virtual async Task OnChannelFilterChangedAsync(Guid? value)
    {
        ChannelFilter = value;
        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task OnPageIndexChangedAsync(int pageIndex)
    {
        PageIndex = pageIndex;
        await RefreshGridAsync();
    }

    protected virtual void OpenSession(Guid sessionId)
    {
        NavigationManager.NavigateTo($"/panel/admin/communications/chat/sessions/{sessionId}");
    }

    protected virtual void OpenTransfer(Guid sessionId)
    {
        TransferSessionId = sessionId;
        IsTransferOpen = true;
    }

    protected virtual Task OnTransferOpenChangedAsync(bool open)
    {
        IsTransferOpen = open;
        return Task.CompletedTask;
    }

    protected virtual Task OnTransferredAsync(ChatSessionDto session)
    {
        return RefreshGridAsync();
    }

    protected virtual string ContactLabel(ChatSessionListDto session)
    {
        if (!string.IsNullOrWhiteSpace(session.ContactDisplayName))
        {
            return session.ContactDisplayName;
        }

        return session.ContactId is Guid id && id != Guid.Empty
            ? L["LinkedContact"]
            : L["LinkedContact:None"];
    }
}
