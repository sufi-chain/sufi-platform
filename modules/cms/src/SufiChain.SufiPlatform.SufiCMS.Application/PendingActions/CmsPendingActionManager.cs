using System.Text.Json;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;
using Volo.Abp.MultiTenancy;
using Volo.Abp.Timing;
using Volo.Abp.Users;

namespace SufiChain.SufiPlatform.SufiCMS.PendingActions;

/// <summary>
/// Creates proposals on behalf of Hooshvare tools. Proposals never execute until the requesting
/// user confirms them in the UI through <see cref="ICmsPendingActionAppService.ConfirmAsync"/>.
/// </summary>
public class CmsPendingActionManager : ITransientDependency
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    protected ICmsPendingActionRepository Repository { get; }
    protected IGuidGenerator GuidGenerator { get; }
    protected ICurrentUser CurrentUser { get; }
    protected ICurrentTenant CurrentTenant { get; }
    protected IClock Clock { get; }

    public CmsPendingActionManager(
        ICmsPendingActionRepository repository,
        IGuidGenerator guidGenerator,
        ICurrentUser currentUser,
        ICurrentTenant currentTenant,
        IClock clock)
    {
        Repository = repository;
        GuidGenerator = guidGenerator;
        CurrentUser = currentUser;
        CurrentTenant = currentTenant;
        Clock = clock;
    }

    public virtual async Task<CmsPendingAction> ProposeAsync<TPayload>(
        CmsPendingActionKind kind,
        string summary,
        TPayload payload,
        Guid? hooshvareSessionId,
        Guid? pageId = null,
        string? culture = null)
    {
        var action = new CmsPendingAction(
            GuidGenerator.Create(),
            kind,
            summary,
            JsonSerializer.Serialize(payload, JsonOptions),
            CurrentUser.GetId(),
            hooshvareSessionId,
            Clock.Now.AddHours(CMSConsts.PendingActionTtlHours),
            pageId,
            culture,
            CurrentTenant.Id);

        return await Repository.InsertAsync(action, autoSave: true);
    }

    public virtual async Task<CmsPendingAction> ReplacePayloadAsync(Guid id, string summary, string payloadJson)
    {
        var action = await Repository.GetAsync(id);
        action.SetSummary(summary);
        action.SetPayload(payloadJson);
        return await Repository.UpdateAsync(action, autoSave: true);
    }

    public static T ReadPayload<T>(string json) where T : new()
    {
        return JsonSerializer.Deserialize<T>(string.IsNullOrWhiteSpace(json) ? "{}" : json, JsonOptions) ?? new T();
    }
}
