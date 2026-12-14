using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.SufiCom.Chat.Permissions;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;
using SufiChain.SufiBlazor.Components;
using SufiChain.SufiBlazor.Components.Data;
using SufiChain.SufiBlazor.Contracts.Data;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Pages.Admin;

[Authorize(ChatPermissions.Sessions.Manage)]
public partial class ChatSessionsPage : ChatComponentBase
{
    private static class LoadingKeys
    {
        public const string LoadSessions = "load-sessions";
        public const string CloseEmpty = "close-empty";
    }

    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    [Inject]
    protected IEmptyAssistantSessionAppService EmptyAssistantSessions { get; set; } = default!;

    [Inject]
    protected NavigationManager NavigationManager { get; set; } = default!;

    private SbDataGrid<ChatSessionListDto>? _gridRef;
    protected int TotalCount { get; set; }
    protected int PageIndex { get; set; }
    protected int PageSize { get; set; } = 20;
    protected string CurrentSorting { get; set; } = string.Empty;
    protected ChatSessionStatus? StatusFilter { get; set; }
    protected ConversationKind? ConversationKindFilter { get; set; }
    protected AccessMode? AccessModeFilter { get; set; }
    protected Guid? ChannelFilter { get; set; }
    protected string? ModuleFilter { get; set; }
    protected IReadOnlyList<ChatInboxChannelDto> ChannelOptions { get; set; } = Array.Empty<ChatInboxChannelDto>();

    protected static IReadOnlyList<ConversationKind> AllConversationKinds { get; } =
        Enum.GetValues<ConversationKind>();

    protected static IReadOnlyList<AccessMode> AllAccessModes { get; } =
        Enum.GetValues<AccessMode>();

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
        var result = await SessionAppService.GetListAsync(new GetChatSessionListInput
        {
            MaxResultCount = request.PageSize,
            SkipCount = Math.Max(0, request.PageIndex * request.PageSize),
            Sorting = request.Sorts.Count > 0
                ? string.Join(", ", request.Sorts.Select(s => s.Direction == SbSortDirection.Descending ? $"{s.Field} DESC" : s.Field))
                : string.IsNullOrWhiteSpace(CurrentSorting)
                    ? nameof(ChatSessionListDto.LastMessageTime) + " DESC"
                    : CurrentSorting,
            Status = ChatSessionListFilterParser.TryParseDefined<ChatSessionStatus>(request.GetFilterValue("Status"), out var status)
                ? status
                : StatusFilter,
            ConversationKind = ChatSessionListFilterParser.TryParseDefined<ConversationKind>(request.GetFilterValue("ConversationKind"), out var kind)
                ? kind
                : ConversationKindFilter,
            AccessMode = ChatSessionListFilterParser.TryParseDefined<AccessMode>(request.GetFilterValue("AccessMode"), out var accessMode)
                ? accessMode
                : AccessModeFilter,
            ChannelId = ChannelFilter,
            Module = string.IsNullOrWhiteSpace(ModuleFilter) ? null : ModuleFilter
        });

        TotalCount = (int)result.TotalCount;
        return new SbDataResponse<ChatSessionListDto>(result.Items, result.TotalCount);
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

    protected virtual async Task CloseEmptyAssistantSessionsAsync()
    {
        var count = await EmptyAssistantSessions.PreviewAsync();
        if (count == 0)
        {
            await Message.InfoAsync(L["EmptyAssistantSessions:None"]);
            return;
        }

        if (!await Message.ConfirmAsync(L["EmptyAssistantSessions:Confirm", count]))
        {
            return;
        }

        await ExecuteWithLoadingAsync(async () =>
        {
            var closed = await EmptyAssistantSessions.CloseAsync();
            await Message.SuccessAsync(L["EmptyAssistantSessions:Closed", closed]);
            await RefreshGridAsync();
        }, LoadingKeys.CloseEmpty);
    }

    protected virtual async Task OnStatusFilterChangedAsync(ChatSessionStatus? value)
    {
        StatusFilter = value;
        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task OnModuleFilterChangedAsync(string? value)
    {
        ModuleFilter = string.IsNullOrWhiteSpace(value) ? null : value;
        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task OnConversationKindFilterChangedAsync(ConversationKind? value)
    {
        ConversationKindFilter = value;
        PageIndex = 0;
        await RefreshGridAsync();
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

    protected virtual async Task OnChannelFilterChangedAsync(Guid? value)
    {
        ChannelFilter = value;
        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task OnAccessModeFilterChangedAsync(AccessMode? value)
    {
        AccessModeFilter = value;
        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual async Task OnPageIndexChangedAsync(int pageIndex)
    {
        PageIndex = pageIndex;
        await RefreshGridAsync();
    }

    protected virtual async Task OnSortChangedAsync(SbSort? sort)
    {
        CurrentSorting = sort == null || string.IsNullOrWhiteSpace(sort.Field)
            ? string.Empty
            : sort.Field + (sort.Direction == SbSortDirection.Descending ? " DESC" : string.Empty);

        PageIndex = 0;
        await RefreshGridAsync();
    }

    protected virtual void OpenSession(Guid sessionId)
    {
        NavigationManager.NavigateTo($"/panel/admin/communications/chat/sessions/{sessionId}");
    }

    [Inject]
    protected IStringLocalizerFactory LocalizerFactory { get; set; } = default!;

    protected virtual string SessionTitle(ChatSessionListDto session) =>
        AssistantSessionTitle.Format(session, L, LocalizerFactory);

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

    protected static SbColor GetStatusChipColor(ChatSessionStatus status) => status switch
    {
        ChatSessionStatus.Open => SbColor.Success,
        ChatSessionStatus.Closed => SbColor.Muted,
        _ => SbColor.Default
    };

    protected static SbColor GetAccessModeChipColor(AccessMode mode) => mode switch
    {
        AccessMode.PublicAnonymous => SbColor.Warning,
        AccessMode.PublicAuthenticated => SbColor.Info,
        AccessMode.Internal => SbColor.Primary,
        _ => SbColor.Default
    };
}
