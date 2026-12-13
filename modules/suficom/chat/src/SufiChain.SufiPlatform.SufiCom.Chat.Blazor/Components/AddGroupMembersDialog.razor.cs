using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

public partial class AddGroupMembersDialog : ChatComponentBase
{
    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public Guid? SessionId { get; set; }

    [Parameter]
    public IReadOnlyCollection<Guid> ExistingMemberUserIds { get; set; } = Array.Empty<Guid>();

    [Parameter]
    public EventCallback OnMembersAdded { get; set; }

    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    protected IReadOnlyList<ChatContactDto> SelectedContacts { get; set; } = Array.Empty<ChatContactDto>();

    private bool _wasOpen;

    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen)
        {
            SelectedContacts = Array.Empty<ChatContactDto>();
        }

        _wasOpen = Open;
    }

    protected async Task OnOpenChangedAsync(bool open)
    {
        Open = open;
        await OpenChanged.InvokeAsync(open);
    }

    protected Task OnSelectedContactsChangedAsync(IReadOnlyList<ChatContactDto> contacts)
    {
        SelectedContacts = contacts;
        return Task.CompletedTask;
    }

    protected async Task AddMembersAsync()
    {
        if (!SessionId.HasValue || SelectedContacts.Count == 0)
        {
            return;
        }

        try
        {
            foreach (var contact in SelectedContacts)
            {
                await SessionAppService.AddParticipantAsync(SessionId.Value, new AddChatParticipantInput
                {
                    UserId = contact.Id,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = contact.DisplayName
                });
            }

            await OnMembersAdded.InvokeAsync();
            await OnOpenChangedAsync(false);
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    protected async Task CloseAsync()
    {
        await OnOpenChangedAsync(false);
    }
}
