using System.Globalization;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.SufiForms.Integration;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.Boards;

/// <summary>
/// Card custom fields from the issue-type form (L-C1) and the ticketing value index.
/// </summary>
public class TicketIndexedCardCustomFieldSource : ITicketCardCustomFieldSource, ITransientDependency
{
    private readonly ITicketIssueTypeRepository _issueTypes;
    private readonly ITicketCustomFieldIndexRepository _values;
    private readonly IFormDefinitionIntegrationService _forms;

    public TicketIndexedCardCustomFieldSource(
        ITicketIssueTypeRepository issueTypes,
        ITicketCustomFieldIndexRepository values,
        IFormDefinitionIntegrationService forms)
    {
        _issueTypes = issueTypes;
        _values = values;
        _forms = forms;
    }

    public async Task<IReadOnlyList<TicketCardCustomFieldDefinitionDto>> GetDefinitionsAsync(
        Guid projectId,
        CancellationToken cancellationToken = default)
    {
        var types = await _issueTypes.GetListByProjectAsync(projectId, cancellationToken);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var result = new List<TicketCardCustomFieldDefinitionDto>();
        foreach (var type in types)
        {
            if (string.IsNullOrWhiteSpace(type.CustomFieldFormKey))
            {
                continue;
            }

            var definition = await _forms.FindByKeyAsync(type.CustomFieldFormKey);
            if (definition == null)
            {
                continue;
            }

            foreach (var field in definition.Fields.OrderBy(item => item.DisplayOrder))
            {
                if (string.IsNullOrWhiteSpace(field.Name) || !seen.Add(field.Name))
                {
                    continue;
                }

                result.Add(new TicketCardCustomFieldDefinitionDto
                {
                    Key = field.Name,
                    DisplayName = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName
                });
            }
        }

        return result;
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, string?>>> GetValuesAsync(
        Guid projectId,
        IReadOnlyCollection<Guid> ticketIds,
        IReadOnlyCollection<string> fieldKeys,
        CancellationToken cancellationToken = default)
    {
        var result = new Dictionary<Guid, IReadOnlyDictionary<string, string?>>();
        if (ticketIds.Count == 0 || fieldKeys.Count == 0)
        {
            return result;
        }

        var ids = ticketIds.ToList();
        var keys = fieldKeys.ToList();
        var rows = await _values.GetListAsync(
            row => ids.Contains(row.TicketId) && row.ProjectId == projectId && keys.Contains(row.FieldKey),
            cancellationToken: cancellationToken);
        foreach (var group in rows.GroupBy(row => row.TicketId))
        {
            var values = new Dictionary<string, string?>(StringComparer.Ordinal);
            foreach (var row in group.OrderBy(row => row.ValueOrdinal))
            {
                values[row.FieldKey] = Display(row);
            }

            result[group.Key] = values;
        }

        return result;
    }

    private static string? Display(TicketCustomFieldIndex row)
    {
        if (!string.IsNullOrWhiteSpace(row.TextValue))
        {
            return row.TextValue;
        }

        if (row.NumericValue.HasValue)
        {
            return row.NumericValue.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (row.DateValue.HasValue)
        {
            return row.DateValue.Value.ToString("u", CultureInfo.InvariantCulture);
        }

        return row.GuidValue?.ToString();
    }
}
