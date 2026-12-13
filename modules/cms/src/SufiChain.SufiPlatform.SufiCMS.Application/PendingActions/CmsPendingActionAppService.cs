using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI.Hooshvare.Agents;
using SufiChain.SufiPlatform.SufiCMS.Localization;
using SufiChain.SufiPlatform.SufiCMS.Permissions;
using Volo.Abp;
using Volo.Abp.Uow;
using Volo.Abp.Users;
using static SufiChain.SufiPlatform.SufiCMS.PendingActions.CmsPendingActionPayloads;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

[Authorize]
public class CmsPendingActionAppService : SufiApplicationService, ICmsPendingActionAppService
{
    protected ICmsPendingActionRepository Repository { get; }
    protected CmsPendingActionExecutor Executor { get; }

    public CmsPendingActionAppService(ICmsPendingActionRepository repository, CmsPendingActionExecutor executor)
    {
        Repository = repository;
        Executor = executor;
        LocalizationResource = typeof(SufiCMSResource);
        ObjectMapperContext = typeof(SufiCMSApplicationModule);
    }

    public virtual async Task<List<CmsPendingActionDto>> GetListAsync(GetCmsPendingActionsInput input)
    {
        var actions = await Repository.GetListByUserAsync(CurrentUser.GetId(), input.HooshvareSessionId, input.Status, input.PageId);
        if (input.Status == CmsPendingActionStatus.Pending)
        {
            // An expired proposal can no longer be confirmed, so it is not offered again (sufi-chain#340).
            var now = Clock.Now;
            actions = actions.Where(action => action.ExpiresAt > now).ToList();
        }

        return actions.Select(Map).ToList();
    }

    public virtual async Task<CmsPendingActionDto> GetAsync(Guid id)
    {
        return Map(await GetOwnedAsync(id));
    }

    public virtual async Task<CmsPendingActionDto> ConfirmAsync(Guid id, ConfirmCmsPendingActionDto input)
    {
        var action = await GetReviewableAsync(id);
        await EnsurePendingAsync(action);

        if (!string.IsNullOrWhiteSpace(input.EditedPayloadJson))
        {
            action.SetPayload(NormalizeEditedPayload(action.Kind, input.EditedPayloadJson!));
        }

        await Executor.CheckAsync(action);

        try
        {
            CmsPendingActionResult result;
            using (var uow = UnitOfWorkManager.Begin(requiresNew: true, isTransactional: true))
            {
                result = await Executor.ExecuteAsync(action, input.UploadedFileId);
                await uow.CompleteAsync();
            }

            action.Confirm(ResultJson(action, result), Clock.Now);
        }
        catch (BusinessException ex)
        {
            action.Fail(ex.Code ?? ex.Message, Clock.Now, PublishAudit(action, published: false));
        }
        catch (HttpRequestException ex)
        {
            action.Fail(ex.Message, Clock.Now, PublishAudit(action, published: false));
        }

        await Repository.UpdateAsync(action, autoSave: true);
        return Map(action);
    }

    public virtual async Task<CmsPendingActionDto> RejectAsync(Guid id)
    {
        var action = await GetReviewableAsync(id);
        await EnsurePendingAsync(action);
        action.Reject(Clock.Now, PublishAudit(action, published: false));
        await Repository.UpdateAsync(action, autoSave: true);
        return Map(action);
    }

    [Authorize(CMSPermissions.Pages.Publish)]
    public virtual async Task<List<CmsPendingActionDto>> GetPublishQueueAsync(Guid? pageId)
    {
        var actions = await Repository.GetPendingByKindAsync(CmsPendingActionKind.PublishPage, pageId, Clock.Now);
        if (CurrentTenant.Id == null)
        {
            actions = actions.Where(action => action.TenantId == null).ToList();
        }

        return actions.Select(Map).ToList();
    }

    protected virtual async Task<CmsPendingAction> GetOwnedAsync(Guid id)
    {
        var action = await Repository.FindAsync(id) ?? throw new BusinessException(CMSErrorCodes.PendingActionNotFound);
        if (action.RequestedByUserId != CurrentUser.GetId())
        {
            throw new BusinessException(CMSErrorCodes.PendingActionNotOwned);
        }

        return action;
    }

    protected virtual async Task<CmsPendingAction> GetReviewableAsync(Guid id)
    {
        var action = await Repository.FindAsync(id) ?? throw new BusinessException(CMSErrorCodes.PendingActionNotFound);
        if (action.Kind == CmsPendingActionKind.PublishPage)
        {
            if (!await AuthorizationService.IsGrantedAsync(CMSPermissions.Pages.Publish))
            {
                throw new BusinessException(CMSErrorCodes.PublishPermissionRequired);
            }

            if (action.TenantId == null && CurrentTenant.Id != null)
            {
                throw new BusinessException(CMSErrorCodes.PendingActionNotOwned);
            }

            return action;
        }

        if (action.RequestedByUserId != CurrentUser.GetId())
        {
            throw new BusinessException(CMSErrorCodes.PendingActionNotOwned);
        }

        return action;
    }

    protected virtual Task EnsurePendingAsync(CmsPendingAction action)
    {
        if (action.IsExpired(Clock.Now))
        {
            throw new BusinessException(CMSErrorCodes.PendingActionExpired);
        }

        if (action.Status != CmsPendingActionStatus.Pending)
        {
            throw new BusinessException(CMSErrorCodes.PendingActionNotPending);
        }

        return Task.CompletedTask;
    }

    /// <summary>Re-serializes the edited payload through its typed shape so unknown fields are dropped.</summary>
    protected virtual string NormalizeEditedPayload(CmsPendingActionKind kind, string json)
    {
        object payload = kind switch
        {
            CmsPendingActionKind.Upload => CmsPendingActionManager.ReadPayload<Upload>(json),
            CmsPendingActionKind.GenerateImage => CmsPendingActionManager.ReadPayload<GenerateImage>(json),
            CmsPendingActionKind.PromoteAttachment => CmsPendingActionManager.ReadPayload<PromoteAttachment>(json),
            CmsPendingActionKind.StyleChange => CmsPendingActionManager.ReadPayload<StyleChange>(json),
            CmsPendingActionKind.SiteDraft => CmsPendingActionManager.ReadPayload<SiteDraft>(json),
            CmsPendingActionKind.ImportSite => CmsPendingActionManager.ReadPayload<ImportSite>(json),
            CmsPendingActionKind.Redirect => CmsPendingActionManager.ReadPayload<Redirect>(json),
            CmsPendingActionKind.SectionPatch => CmsPendingActionManager.ReadPayload<SectionPatch>(json),
            CmsPendingActionKind.PublishPage => CmsPendingActionManager.ReadPayload<PublishPage>(json),
            _ => throw new BusinessException(CMSErrorCodes.PendingActionNotPending)
        };

        return JsonSerializer.Serialize(payload, payload.GetType(), CmsPendingActionManager.JsonOptions);
    }

    protected static CmsPendingActionDto Map(CmsPendingAction action) => new()
    {
        Id = action.Id,
        Kind = action.Kind,
        PageId = action.PageId,
        Culture = action.Culture,
        Summary = action.Summary,
        PayloadJson = action.PayloadJson,
        RequestedByUserId = action.RequestedByUserId,
        HooshvareSessionId = action.HooshvareSessionId,
        Status = action.Status,
        ExpiresAt = action.ExpiresAt,
        ResultJson = action.ResultJson,
        Error = action.Error,
        CreationTime = action.CreationTime,
        ResolvedAt = action.ResolvedAt
    };

    private static string ResultJson(CmsPendingAction action, CmsPendingActionResult result)
    {
        return action.Kind == CmsPendingActionKind.PublishPage
            ? AgentPublishAudit.Json(action.Id, result.Published)
            : JsonSerializer.Serialize(result, CmsPendingActionManager.JsonOptions);
    }

    private static string? PublishAudit(CmsPendingAction action, bool published)
    {
        return action.Kind == CmsPendingActionKind.PublishPage
            ? AgentPublishAudit.Json(action.Id, published)
            : null;
    }
}
