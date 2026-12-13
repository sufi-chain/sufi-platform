using System;
using System.Threading.Tasks;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// The robots editor keeps its text until the debounced dirty callback. Save used to stay disabled
/// while that bound string still matched the stored body, so the click did nothing and showed no message.
/// Save reads the editor first, then stores that text, and always reports success or a read failure.
/// </summary>
public sealed class CmsRobotsSaveSession
{
    public const string ReadFailedKey = CmsSiteCodeSession.ReadFailedKey;

    public bool Updated { get; private set; }
    public string? StoredBody { get; private set; }
    public string? ErrorKey { get; private set; }

    public async Task<bool> SaveAsync(Func<Task<string>> readEditor, Func<string, Task<string>> update)
    {
        string body;
        try
        {
            body = await readEditor() ?? string.Empty;
        }
        catch (Exception)
        {
            ErrorKey = ReadFailedKey;
            Updated = false;
            return false;
        }

        StoredBody = await update(body);
        Updated = true;
        ErrorKey = null;
        return true;
    }
}
