using System.Globalization;
using System.Text.Json;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.IssueTypes;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Repositories;
using SufiChain.SufiPlatform.HelpDesk.Ticketing.Tickets;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Integration;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace SufiChain.SufiPlatform.HelpDesk.Ticketing.CustomFields;

public class TicketCustomFieldWriter : ITransientDependency
{
    private readonly ITicketIssueTypeRepository _types;
    private readonly ITicketRepository _tickets;
    private readonly ITicketCustomFieldIndexRepository _index;
    private readonly IFormDefinitionIntegrationService _definitions;
    private readonly IFormRecordIntegrationService _records;
    private readonly IGuidGenerator _guids;

    public TicketCustomFieldWriter(
        ITicketIssueTypeRepository types,
        ITicketRepository tickets,
        ITicketCustomFieldIndexRepository index,
        IFormDefinitionIntegrationService definitions,
        IFormRecordIntegrationService records,
        IGuidGenerator guids)
    {
        _types = types;
        _tickets = tickets;
        _index = index;
        _definitions = definitions;
        _records = records;
        _guids = guids;
    }

    public virtual async Task SaveAsync(Ticket ticket, IReadOnlyList<TicketCustomFieldInput> values, CancellationToken cancellationToken = default)
    {
        if (!ticket.IssueTypeId.HasValue)
        {
            return;
        }

        var type = await _types.GetAsync(ticket.IssueTypeId.Value, cancellationToken: cancellationToken);
        if (string.IsNullOrWhiteSpace(type.CustomFieldFormKey))
        {
            return;
        }

        var definition = await _definitions.FindByKeyAsync(type.CustomFieldFormKey)
            ?? throw new BusinessException(TicketingErrorCodes.CustomFieldFormNotFound).WithData("FormKey", type.CustomFieldFormKey);
        var payload = ToPayload(values);
        var record = await _records.UpsertByExternalReferenceAsync(type.CustomFieldFormKey, new CreateUpdateFormRecordDto
        {
            Values = payload,
            SourceModule = TicketingConsts.CustomFieldSourceModule,
            ExternalReference = ticket.Id.ToString("D")
        });
        ticket.SetCustomFieldFormRecord(record.Id);
        if (type.CustomFieldFormDefinitionId != definition.Id)
        {
            type.SetCustomFieldForm(definition.Id, definition.Key);
            await _types.UpdateAsync(type, autoSave: false, cancellationToken: cancellationToken);
        }

        await ReplaceIndexAsync(ticket, definition, payload, cancellationToken);
    }

    public virtual async Task<List<TicketCustomFieldValueDto>> ReadAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        if (!ticket.IssueTypeId.HasValue)
        {
            return [];
        }

        var type = await _types.FindAsync(ticket.IssueTypeId.Value, cancellationToken: cancellationToken);
        if (type == null || string.IsNullOrWhiteSpace(type.CustomFieldFormKey))
        {
            return [];
        }

        var definition = await _definitions.FindByKeyAsync(type.CustomFieldFormKey);
        var stored = await _records.GetByExternalReferenceAsync(type.CustomFieldFormKey, ticket.Id.ToString("D"));
        var record = stored.FirstOrDefault();
        var values = record?.Values ?? new Dictionary<string, object?>();
        if (definition == null)
        {
            return values.Select(pair => new TicketCustomFieldValueDto
            {
                FieldKey = pair.Key,
                Label = pair.Key,
                Value = Convert.ToString(pair.Value, CultureInfo.InvariantCulture)
            }).ToList();
        }

        return definition.Fields
            .OrderBy(field => field.DisplayOrder)
            .Select(field => new TicketCustomFieldValueDto
            {
                FieldKey = field.Name,
                Label = string.IsNullOrWhiteSpace(field.DisplayName) ? field.Name : field.DisplayName,
                Kind = TicketCustomFieldKinds.From(field.FieldType),
                Value = values.TryGetValue(field.Name, out var raw) ? Display(raw) : null
            })
            .ToList();
    }

    public virtual async Task RebuildFromRecordAsync(Guid formRecordId, CancellationToken cancellationToken = default)
    {
        var record = await _records.FindAsync(formRecordId);
        if (record == null
            || !string.Equals(record.SourceModule, TicketingConsts.CustomFieldSourceModule, StringComparison.Ordinal)
            || !Guid.TryParse(record.ExternalReference, out var ticketId))
        {
            return;
        }

        var ticket = await _tickets.FindAsync(ticketId, cancellationToken: cancellationToken);
        if (ticket == null)
        {
            return;
        }

        var definition = await _definitions.FindByKeyAsync(record.FormKey);
        if (definition == null)
        {
            return;
        }

        ticket.SetCustomFieldFormRecord(record.Id);
        await _tickets.UpdateAsync(ticket, autoSave: false, cancellationToken: cancellationToken);
        await ReplaceIndexAsync(ticket, definition, record.Values, cancellationToken);
    }

    private static string? Display(object? raw)
    {
        if (raw is null)
        {
            return null;
        }

        if (raw is JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.String => element.GetString(),
                JsonValueKind.Null => null,
                _ => element.GetRawText()
            };
        }

        return Convert.ToString(raw, CultureInfo.InvariantCulture);
    }

    private async Task ReplaceIndexAsync(
        Ticket ticket,
        FormDefinitionDto definition,
        IReadOnlyDictionary<string, object?> values,
        CancellationToken cancellationToken)
    {
        var schema = definition.Fields.Select(field => new TicketCustomFieldSchemaField
        {
            Name = field.Name,
            Kind = TicketCustomFieldKinds.From(field.FieldType),
            IsIndexable = field.IsIndexable || TicketCustomFieldKinds.AllowsMany(field.FieldType),
            AllowsMany = TicketCustomFieldKinds.AllowsMany(field.FieldType)
        });
        var drafts = TicketCustomFieldIndexBuilder.Build(schema, values);
        var rows = drafts.Select(draft => new TicketCustomFieldIndex(
                _guids.Create(),
                ticket.TenantId,
                ticket.Id,
                ticket.ProjectId,
                ticket.IssueTypeId,
                definition.Id,
                draft.FieldKey,
                draft.ValueOrdinal)
            .SetText(draft.TextValue)
            .SetNumeric(draft.NumericValue)
            .SetDate(draft.DateValue)
            .SetGuid(draft.GuidValue))
            .ToList();
        await _index.ReplaceForTicketAsync(ticket.Id, rows, cancellationToken);
    }

    private static Dictionary<string, object?> ToPayload(IReadOnlyList<TicketCustomFieldInput> values)
    {
        var payload = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in values.Where(item => !string.IsNullOrWhiteSpace(item.FieldKey)).GroupBy(item => item.FieldKey, StringComparer.OrdinalIgnoreCase))
        {
            var items = group.Select(item => item.Value).Where(item => !string.IsNullOrWhiteSpace(item)).Cast<string>().ToList();
            if (items.Count == 0)
            {
                payload[group.Key] = null;
            }
            else if (items.Count == 1)
            {
                payload[group.Key] = items[0];
            }
            else
            {
                payload[group.Key] = items;
            }
        }

        return payload;
    }
}
