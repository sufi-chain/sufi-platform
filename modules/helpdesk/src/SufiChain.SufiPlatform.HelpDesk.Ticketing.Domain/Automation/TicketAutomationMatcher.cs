using System.Globalization;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Automation;

public static class TicketAutomationMatcher
{
    public static bool TriggerMatches(TicketAutomationRule rule, TicketAutomationFacts facts)
    {
        if (!rule.IsEnabled || rule.Trigger != facts.Trigger)
        {
            return false;
        }

        if (rule.ProjectId != null && rule.ProjectId != facts.ProjectId)
        {
            return false;
        }

        if (facts.Trigger == TicketAutomationTriggerKind.Transitioned)
        {
            if (rule.FromWorkflowStatusId != null && rule.FromWorkflowStatusId != facts.FromStatusId)
            {
                return false;
            }

            if (rule.ToWorkflowStatusId != null && rule.ToWorkflowStatusId != facts.ToStatusId)
            {
                return false;
            }
        }

        if (facts.Trigger == TicketAutomationTriggerKind.FieldChanged &&
            rule.ChangedField != null &&
            rule.ChangedField != facts.ChangedField)
        {
            return false;
        }

        return true;
    }

    public static bool ConditionsMatch(TicketAutomationRule rule, TicketAutomationFacts facts)
    {
        foreach (var condition in rule.Conditions.OrderBy(item => item.SortOrder))
        {
            if (!Matches(condition, ReadField(facts, condition.Field)))
            {
                return false;
            }
        }

        return true;
    }

    public static string? ReadField(TicketAutomationFacts facts, TicketAutomationField field)
    {
        return field switch
        {
            TicketAutomationField.Priority => facts.Priority.ToString(),
            TicketAutomationField.Assignee => FormatGuid(facts.AssignedAgentId),
            TicketAutomationField.Subject => facts.Subject,
            TicketAutomationField.Description => facts.Description,
            TicketAutomationField.WorkflowStatus => facts.WorkflowStatusId.ToString("D"),
            TicketAutomationField.Project => FormatGuid(facts.ProjectId),
            TicketAutomationField.Category => FormatGuid(facts.CategoryId),
            TicketAutomationField.Channel => facts.Channel.ToString(),
            TicketAutomationField.Requester => FormatGuid(facts.RequesterUserId),
            _ => null
        };
    }

    public static bool Matches(TicketAutomationCondition condition, string? actual)
    {
        var value = actual?.Trim() ?? string.Empty;
        var expected = condition.Value?.Trim() ?? string.Empty;
        return condition.Operator switch
        {
            TicketAutomationOperator.IsEmpty => value.Length == 0,
            TicketAutomationOperator.IsNotEmpty => value.Length > 0,
            TicketAutomationOperator.Contains => value.Contains(expected, StringComparison.OrdinalIgnoreCase),
            TicketAutomationOperator.NotEquals => !string.Equals(value, expected, StringComparison.OrdinalIgnoreCase),
            _ => string.Equals(value, expected, StringComparison.OrdinalIgnoreCase)
        };
    }

    public static string FormatGuid(Guid? id) =>
        id == null || id == Guid.Empty ? string.Empty : id.Value.ToString("D", CultureInfo.InvariantCulture);
}
