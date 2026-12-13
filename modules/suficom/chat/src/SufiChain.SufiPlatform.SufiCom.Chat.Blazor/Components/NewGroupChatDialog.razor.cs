using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCom.Chat.Contacts;
using SufiChain.SufiPlatform.SufiCom.Chat.Messages;
using SufiChain.SufiPlatform.SufiCom.Chat.Sessions;

namespace SufiChain.SufiPlatform.SufiCom.Chat.Blazor.Components;

public partial class NewGroupChatDialog : ChatComponentBase
{
    [Parameter]
    public bool Open { get; set; }

    [Parameter]
    public EventCallback<bool> OpenChanged { get; set; }

    [Parameter]
    public EventCallback<Guid> OnCreated { get; set; }

    [Inject]
    protected IChatSessionAppService SessionAppService { get; set; } = default!;

    protected CreateGroupChatSessionInput Input { get; set; } = new();

    protected IReadOnlyList<ChatContactDto> SelectedContacts { get; set; } = Array.Empty<ChatContactDto>();

    protected bool CanCreate =>
        !string.IsNullOrWhiteSpace(Input.Title) && SelectedContacts.Count > 0;

    private bool _wasOpen;

    protected override void OnParametersSet()
    {
        if (Open && !_wasOpen)
        {
            Input = new CreateGroupChatSessionInput();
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

    protected async Task CreateAsync()
    {
        if (!CanCreate)
        {
            return;
        }

        try
        {
            Input.Participants = SelectedContacts
                .Select(contact => new AddChatParticipantInput
                {
                    UserId = contact.Id,
                    ParticipantKind = ChatMessageSenderKind.Visitor,
                    DisplayName = contact.DisplayName
                })
                .ToList();

            var session = await SessionAppService.CreateGroupSessionAsync(Input);
            await OnCreated.InvokeAsync(session.Id);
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
