using Microsoft.AspNetCore.Authorization;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.HelpDesk.Features;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Permissions;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Features;
using Volo.Abp.Uow;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Collaboration;

[RequiresFeature(HelpDeskFeatures.Names.Ticketing)]
[Authorize(TicketingPermissions.Tickets.Default)]
public class TicketBulkEditAppService : SufiApplicationService, ITicketBulkEditAppService
{
    private readonly ITicketAppService _tickets;
    private readonly TicketLabelEditor _labels;
    private readonly IUnitOfWorkManager _unitOfWorkManager;

    public TicketBulkEditAppService(
        ITicketAppService tickets,
        TicketLabelEditor labels,
        IUnitOfWorkManager unitOfWorkManager)
    {
        _tickets = tickets;
        _labels = labels;
        _unitOfWorkManager = unitOfWorkManager;
    }

    public virtual async Task<BulkEditTicketsResultDto> ApplyAsync(BulkEditTicketsInput input)
    {
        input ??= new BulkEditTicketsInput();
        var ids = (input.TicketIds ?? []).Where(id => id != Guid.Empty).Distinct().ToList();
        var addLabels = Split(input.AddLabels);
        var removeLabels = Split(input.RemoveLabels);
        var hasStatus = input.ToStatusId is Guid statusId && statusId != Guid.Empty;
        var hasAssignee = input.AssigneeId is Guid assigneeId && assigneeId != Guid.Empty;
        var hasPriority = input.Priority.HasValue;
        var hasLabels = addLabels.Count > 0 || removeLabels.Count > 0;
        if (ids.Count == 0 || (!hasStatus && !hasAssignee && !hasPriority && !hasLabels))
        {
            throw new BusinessException(TicketingErrorCodes.BulkEditEmpty);
        }

        if (ids.Count > TicketingConsts.MaxBulkEditCount)
        {
            throw new BusinessException(TicketingErrorCodes.BulkEditTooMany).WithData("0", TicketingConsts.MaxBulkEditCount);
        }

        if (hasAssignee)
        {
            await AuthorizationService.CheckAsync(TicketingPermissions.Assign);
        }

        if (hasPriority || hasLabels)
        {
            await AuthorizationService.CheckAsync(TicketingPermissions.Tickets.Update);
        }

        var result = new BulkEditTicketsResultDto();
        foreach (var id in ids)
        {
            using var unitOfWork = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: true);
            try
            {
                if (hasStatus)
                {
                    await _tickets.SubmitTransitionAsync(id, new SubmitTicketTransitionInput
                    {
                        ToStatusId = input.ToStatusId!.Value,
                        Comment = input.TransitionComment,
                        Fields = input.TransitionFields
                    });
                }

                if (hasPriority)
                {
                    await _tickets.SetPriorityAsync(id, input.Priority!.Value);
                }

                if (hasAssignee)
                {
                    await _tickets.AssignAsync(id, input.AssigneeId!.Value);
                }

                foreach (var label in addLabels)
                {
                    await _labels.AddAsync(id, label);
                }

                foreach (var label in removeLabels)
                {
                    await _labels.RemoveAsync(id, label);
                }

                await unitOfWork.CompleteAsync();
                result.UpdatedCount++;
            }
            catch (Exception ex) when (ex is BusinessException or AbpAuthorizationException or ArgumentException)
            {
                await unitOfWork.RollbackAsync();
                result.Failures.Add(new BulkEditTicketFailureDto
                {
                    TicketId = id,
                    ErrorCode = FailureCode(ex)
                });
            }
        }

        return result;
    }

    private static List<string> Split(IEnumerable<string>? labels)
    {
        var names = new List<string>();
        if (labels == null)
        {
            return names;
        }

        foreach (var label in labels)
        {
            if (string.IsNullOrWhiteSpace(label))
            {
                continue;
            }

            foreach (var part in label.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (names.Contains(part, StringComparer.OrdinalIgnoreCase))
                {
                    continue;
                }

                names.Add(part);
            }
        }

        return names;
    }

    private static string FailureCode(Exception exception) => exception switch
    {
        BusinessException business when !string.IsNullOrWhiteSpace(business.Code) => business.Code!,
        AbpAuthorizationException denied when !string.IsNullOrWhiteSpace(denied.Code) => denied.Code!,
        _ => TicketingErrorCodes.LabelInvalid
    };
}
