namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Pages;

/// <summary>
/// Create-and-edit remembers the post it already created.
/// A failed open, or a second click, navigates to that post instead of creating another.
/// </summary>
public sealed class CmsCreateAndEditSession
{
    public Guid? CreatedId { get; private set; }

    public bool DialogOpen { get; private set; } = true;

    public int CreateCount { get; private set; }

    public string? OpenError { get; private set; }

    public Guid? NavigatedTo { get; private set; }

    public void Reset()
    {
        CreatedId = null;
        DialogOpen = true;
        CreateCount = 0;
        OpenError = null;
        NavigatedTo = null;
    }

    public async Task CompleteAsync(Func<Task<Guid>> create, Func<Guid, Task> navigate)
    {
        if (CreatedId is Guid existing)
        {
            DialogOpen = false;
            OpenError = null;
            await navigate(existing);
            NavigatedTo = existing;
            return;
        }

        CreateCount++;
        var id = await create();
        CreatedId = id;
        DialogOpen = false;
        try
        {
            await navigate(id);
            NavigatedTo = id;
        }
        catch (Exception exception)
        {
            OpenError = exception.Message;
        }
    }
}
