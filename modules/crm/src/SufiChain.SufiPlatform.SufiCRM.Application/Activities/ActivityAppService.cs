using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Dtos;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiCRM.Deals;
using SufiChain.SufiPlatform.SufiCRM.Features;
using SufiChain.SufiPlatform.SufiCRM.Localization;
using SufiChain.SufiPlatform.SufiCRM.Permissions;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Features;

namespace SufiChain.SufiPlatform.SufiCRM.Activities;

[Authorize(CrmDealPermissions.Activities.Default)]
[RequiresFeature(SufiCrmDealFeatures.Enable)]
public class ActivityAppService : SufiApplicationService, IActivityAppService
{
    private readonly IRepository<Activity, Guid> _activities;

    public ActivityAppService(IRepository<Activity, Guid> activities)
    {
        _activities = activities;
        LocalizationResource = typeof(CrmResource);
    }

    public virtual async Task<ActivityDto> GetAsync(Guid id)
    {
        return Map(await _activities.GetAsync(id));
    }

    public virtual async Task<PagedResultDto<ActivityDto>> GetListAsync(GetActivitiesInput input)
    {
        var query = await _activities.GetQueryableAsync();
        if (input.DealId.HasValue)
        {
            query = query.Where(x => x.DealId == input.DealId);
        }

        if (input.ContactId.HasValue)
        {
            query = query.Where(x => x.ContactId == input.ContactId);
        }

        if (input.CompanyId.HasValue)
        {
            query = query.Where(x => x.CompanyId == input.CompanyId);
        }

        if (!string.IsNullOrWhiteSpace(input.Keyword))
        {
            var keyword = input.Keyword.Trim();
            query = query.Where(x =>
                x.Subject.Contains(keyword) ||
                (x.Body != null && x.Body.Contains(keyword)));
        }

        var total = await AsyncExecuter.CountAsync(query);
        var items = await AsyncExecuter.ToListAsync(
            query.OrderByDescending(x => x.OccurredAt).Skip(input.SkipCount).Take(input.MaxResultCount));
        return new PagedResultDto<ActivityDto>(total, items.Select(Map).ToList());
    }

    [Authorize(CrmDealPermissions.Activities.Create)]
    public virtual async Task<ActivityDto> CreateAsync(CreateUpdateActivityDto input)
    {
        var activity = new Activity(
            GuidGenerator.Create(),
            CurrentTenant.Id,
            input.Subject,
            input.Type,
            input.OccurredAt ?? Clock.Now,
            input.DealId,
            input.ContactId,
            input.CompanyId,
            input.Body);
        await _activities.InsertAsync(activity, autoSave: true);
        return Map(activity);
    }

    [Authorize(CrmDealPermissions.Activities.Edit)]
    public virtual async Task<ActivityDto> UpdateAsync(Guid id, CreateUpdateActivityDto input)
    {
        var activity = await _activities.GetAsync(id);
        activity.SetSubject(input.Subject);
        activity.SetBody(input.Body);
        activity.SetType(input.Type);
        activity.SetOccurredAt(input.OccurredAt ?? activity.OccurredAt);
        activity.SetTargets(input.DealId, input.ContactId, input.CompanyId);
        await _activities.UpdateAsync(activity, autoSave: true);
        return Map(activity);
    }

    [Authorize(CrmDealPermissions.Activities.Delete)]
    public virtual async Task DeleteAsync(Guid id)
    {
        await _activities.DeleteAsync(id);
    }

    private static ActivityDto Map(Activity activity)
    {
        return new ActivityDto
        {
            Id = activity.Id,
            Subject = activity.Subject,
            Body = activity.Body,
            Type = activity.Type,
            OccurredAt = activity.OccurredAt,
            DealId = activity.DealId,
            ContactId = activity.ContactId,
            CompanyId = activity.CompanyId,
            CreationTime = activity.CreationTime,
            CreatorId = activity.CreatorId,
            LastModificationTime = activity.LastModificationTime,
            LastModifierId = activity.LastModifierId
        };
    }
}
