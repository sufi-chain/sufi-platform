using Microsoft.AspNetCore.Components;
using SufiChain.SufiPlatform.SufiCMS.Delivery;

namespace SufiChain.SufiPlatform.SufiCMS.Blazor.Components.Site;

public partial class CmsCustomDomainsPanel : CMSComponentBase
{
    [Inject] protected ICmsCustomDomainAppService CustomDomains { get; set; } = default!;

    private readonly List<CmsCustomDomainDto> _domains = new();
    private string _host = string.Empty;
    private bool _busy;
    private bool _hostOnly;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        _hostOnly = CurrentTenant.Id == null;
        if (_hostOnly)
        {
            return;
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        try
        {
            _domains.Clear();
            _domains.AddRange(await CustomDomains.GetListAsync());
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
    }

    private async Task AddAsync()
    {
        if (_busy || string.IsNullOrWhiteSpace(_host))
        {
            return;
        }

        _busy = true;
        try
        {
            await CustomDomains.AddAsync(new AddCmsCustomDomainDto { Host = _host });
            _host = string.Empty;
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task VerifyAsync(Guid id)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            await CustomDomains.VerifyAsync(id);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task RemoveAsync(Guid id)
    {
        if (_busy)
        {
            return;
        }

        _busy = true;
        try
        {
            await CustomDomains.DeleteAsync(id);
            await LoadAsync();
        }
        catch (Exception exception)
        {
            await HandleErrorAsync(exception);
        }
        finally
        {
            _busy = false;
        }
    }
}
