using Microsoft.JSInterop;

namespace SufiChain.SufiPlatform.HelpDesk.LiveChat.Blazor.Pages.Admin.Console;

/// <summary>
/// Claim is a button inside the queue row. The row must not also open the session
/// for that same click, and a transcript scroll failure must not tear down the circuit.
/// </summary>
public static class LiveChatClaimInteraction
{
    public static bool RowShouldSelect(bool claimOwnsTheClick) => !claimOwnsTheClick;

    public static bool ScrollFailureIsBenign(Exception exception) =>
        exception is JSDisconnectedException
            or JSException
            or InvalidOperationException
            or InvalidCastException
            or ArgumentException
            or ObjectDisposedException;
}
