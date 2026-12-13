using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using SufiChain.SufiPlatform.SufiCom.Communication;
using SufiChain.SufiPlatform.SufiCom.Inbox;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.SufiCom.Notifications;

[ExposeServices(typeof(ISensitiveInAppNotificationPublisher))]
public class SensitiveInAppNotificationPublisher :
    ISensitiveInAppNotificationPublisher,
    ITransientDependency
{
    protected InboxNotificationManager NotificationManager { get; }
    protected TemplateRenderingService TemplateRenderingService { get; }
    protected RecipientNotificationCultureResolver CultureResolver { get; }
    protected ICurrentTenant CurrentTenant { get; }

    public SensitiveInAppNotificationPublisher(
        InboxNotificationManager notificationManager,
        TemplateRenderingService templateRenderingService,
        RecipientNotificationCultureResolver cultureResolver,
        ICurrentTenant currentTenant)
    {
        NotificationManager = notificationManager;
        TemplateRenderingService = templateRenderingService;
        CultureResolver = cultureResolver;
        CurrentTenant = currentTenant;
    }

    [UnitOfWork]
    public virtual async Task<bool> PublishAsync(
        SensitiveInAppNotificationRequest request,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(request, nameof(request));

        if (request.NotificationId == Guid.Empty)
        {
            throw new AbpException("A stable notification id is required for sensitive inbox delivery.");
        }

        if (request.UserId == Guid.Empty)
        {
            throw new AbpException("An explicit host user is required for sensitive inbox delivery.");
        }

        Check.NotNullOrWhiteSpace(request.Title, nameof(request.Title));
        Check.NotNullOrWhiteSpace(request.TemplateName, nameof(request.TemplateName));
        Check.NotNullOrWhiteSpace(request.Source, nameof(request.Source));

        using (CurrentTenant.Change(null))
        {
            var culture = await CultureResolver.ResolveAsync(request.UserId, request.Culture);
            using var cultureScope = CultureHelper.Use(CultureInfo.GetCultureInfo(culture));

            var body = await TemplateRenderingService.RenderAsync(
                request.TemplateName,
                request.TemplateData,
                culture);

            return await NotificationManager.CreateSensitiveAsync(
                request.NotificationId,
                request.UserId,
                request.Title,
                body,
                (SufiChain.SufiPlatform.SufiCom.Inbox.InboxNotificationSeverity)(int)request.Severity,
                request.Category,
                request.Source,
                request.Url,
                cancellationToken);
        }
    }
}
