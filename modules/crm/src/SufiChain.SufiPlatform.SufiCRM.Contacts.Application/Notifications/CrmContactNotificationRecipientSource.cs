using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Permissions;
using SufiChain.SufiPlatform.SufiCom.Notifications;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Linq;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts.Notifications;

/// <summary>
/// Fills the notification composer from CRM contacts. SufiCom does not reference CRM.
/// </summary>
public class CrmContactNotificationRecipientSource : INotificationRecipientSource, ITransientDependency
{
    public const string SourceName = "crm-contacts";

    public const int MaxPageSize = 20;

    private readonly IContactRepository _contacts;
    private readonly IPermissionChecker _permissionChecker;
    private readonly IAsyncQueryableExecuter _asyncExecuter;

    public CrmContactNotificationRecipientSource(
        IContactRepository contacts,
        IPermissionChecker permissionChecker,
        IAsyncQueryableExecuter asyncExecuter)
    {
        _contacts = contacts;
        _permissionChecker = permissionChecker;
        _asyncExecuter = asyncExecuter;
    }

    public string Name => SourceName;

    public virtual Task<bool> IsAvailableAsync(CancellationToken cancellationToken = default)
    {
        return _permissionChecker.IsGrantedAsync(ContactsPermissions.Contacts.Default);
    }

    public virtual async Task<NotificationRecipientSearchResult> SearchAsync(
        NotificationRecipientSearchInput input,
        CancellationToken cancellationToken = default)
    {
        if (!await IsAvailableAsync(cancellationToken))
        {
            return new NotificationRecipientSearchResult();
        }

        input ??= new NotificationRecipientSearchInput();
        var query = CrmContactRecipientQuery.Apply(await _contacts.GetQueryableAsync(), input);
        var totalCount = await _asyncExecuter.CountAsync(query, cancellationToken);
        var pageSize = input.MaxResultCount <= 0 ? MaxPageSize : Math.Min(input.MaxResultCount, MaxPageSize);
        var skip = input.SkipCount < 0 ? 0 : input.SkipCount;
        var contacts = await _asyncExecuter.ToListAsync(
            query.OrderByDescending(x => x.CreationTime).Skip(skip).Take(pageSize),
            cancellationToken);

        return new NotificationRecipientSearchResult
        {
            TotalCount = totalCount,
            Items = contacts.Select(CrmContactRecipientQuery.ToHit).ToList()
        };
    }
}
