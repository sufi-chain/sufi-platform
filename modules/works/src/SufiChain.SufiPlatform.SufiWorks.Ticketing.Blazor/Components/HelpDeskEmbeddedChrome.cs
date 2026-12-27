using Microsoft.AspNetCore.Components;

namespace SufiChain.SufiPlatform.SufiWorks.Ticketing.Blazor.Components;

/// <summary>
/// The page toolbar renders outside the component tree, so a cascading value
/// never reaches the back button. This circuit state does.
/// </summary>
public sealed class HelpDeskEmbeddedChrome
{
    public EventCallback Back { get; private set; }

    public event Action? Changed;

    public void SetBack(EventCallback back)
    {
        Back = back;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (!Back.HasDelegate)
        {
            return;
        }

        Back = default;
        Changed?.Invoke();
    }
}
