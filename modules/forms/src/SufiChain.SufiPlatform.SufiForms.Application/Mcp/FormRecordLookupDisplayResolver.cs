using System.Text.Json;
using SufiChain.SufiPlatform.Identity.Integration;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp.Authorization;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Mcp;

/// <summary>Enriches MCP results with readable lookup labels without changing stored record values.</summary>
public class FormRecordLookupDisplayResolver : ITransientDependency
{
    private readonly IFormDefinitionRepository _definitions;
    private readonly IOrganizationUnitIntegrationService _organizationUnits;

    public FormRecordLookupDisplayResolver(IFormDefinitionRepository definitions,
        IOrganizationUnitIntegrationService organizationUnits)
    {
        _definitions = definitions;
        _organizationUnits = organizationUnits;
    }

    public virtual async Task ResolveAsync(IEnumerable<FormRecordDto> records)
    {
        var entries = new List<FormRecordLookupDisplayValueDto>();
        foreach (var group in records.GroupBy(record => record.FormDefinitionId))
        {
            var definition = await _definitions.GetAsync(group.Key, includeDetails: true);
            var lookupFields = definition.Fields.Where(field => field.FieldType is
                FormFieldType.OrganizationUnitLookup or FormFieldType.OrganizationUnitsLookup).ToList();

            foreach (var record in group)
            {
                foreach (var field in lookupFields)
                {
                    if (!record.Values.TryGetValue(field.Name, out var raw)) continue;
                    var values = ReadIds(raw).Select(id => new FormRecordLookupDisplayValueDto { Id = id }).ToList();
                    record.LookupDisplayValues[field.Name] = values;
                    entries.AddRange(values);
                }
            }
        }

        var names = new Dictionary<Guid, string>();
        try
        {
            foreach (var batch in entries.Select(entry => entry.Id).Distinct().Chunk(500))
            {
                var resolved = await _organizationUnits.GetDisplayNamesAsync(new OrganizationUnitDisplayNamesInput
                {
                    Ids = batch.ToList()
                });
                foreach (var unit in resolved) names[unit.Id] = unit.DisplayName;
            }
        }
        catch (AbpAuthorizationException)
        {
            // Record access does not grant Identity access. Leave labels explicitly unresolved.
            return;
        }

        foreach (var entry in entries)
        {
            if (names.TryGetValue(entry.Id, out var name)) entry.DisplayName = name;
        }
    }

    private static IEnumerable<Guid> ReadIds(object? raw)
    {
        if (raw == null) return Array.Empty<Guid>();
        var value = raw is JsonElement json ? json : JsonSerializer.SerializeToElement(raw);
        var values = value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().ToArray()
            : new[] { value };
        return values
            .Where(item => item.ValueKind == JsonValueKind.String)
            .Select(item => Guid.TryParse(item.GetString(), out var id) ? id : Guid.Empty)
            .Where(id => id != Guid.Empty)
            .Distinct()
            .ToArray();
    }
}
