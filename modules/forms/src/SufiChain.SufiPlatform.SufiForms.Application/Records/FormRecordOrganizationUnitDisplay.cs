using System.Text.Json;
using Microsoft.Extensions.Localization;
using SufiChain.SufiPlatform.Identity;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Localization;
using SufiChain.SufiPlatform.SufiForms.Records.Dtos;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Resolves organization-unit lookup labels for one page of records.
/// The Identity repository keeps its tenant and soft-delete filters, so another tenant's unit
/// and a deleted unit are both reported as not found. Ids are loaded in batches, not per row.
/// </summary>
public class FormRecordOrganizationUnitDisplay : ITransientDependency
{
    public const string NotFoundKey = "Forms.OrganizationUnitNotFound";
    public const int BatchSize = 500;

    private readonly IOrganizationUnitRepository _organizationUnits;
    private readonly IStringLocalizer<SufiFormsResource> _localizer;

    public FormRecordOrganizationUnitDisplay(
        IOrganizationUnitRepository organizationUnits,
        IStringLocalizer<SufiFormsResource> localizer)
    {
        _organizationUnits = organizationUnits;
        _localizer = localizer;
    }

    public virtual async Task ApplyAsync(FormDefinition definition, IReadOnlyList<FormRecordDto> records)
    {
        var fields = OrganizationUnitFields(definition);
        if (fields.Count == 0 || records.Count == 0)
        {
            return;
        }

        var entries = new List<FormRecordLookupDisplayValueDto>();
        foreach (var record in records)
        {
            foreach (var field in fields)
            {
                if (!record.Values.TryGetValue(field.Name, out var raw))
                {
                    continue;
                }

                var values = ReadIds(raw)
                    .Select(id => new FormRecordLookupDisplayValueDto { Id = id })
                    .ToList();
                record.LookupDisplayValues[field.Name] = values;
                entries.AddRange(values);
            }
        }

        var labels = await GetLabelsAsync(entries.Select(entry => entry.Id));
        foreach (var entry in entries)
        {
            if (labels.TryGetValue(entry.Id, out var name))
            {
                entry.DisplayName = name;
            }
        }
    }

    public virtual async Task<IReadOnlyDictionary<Guid, string>> ResolveJsonAsync(
        FormDefinition definition,
        IEnumerable<string?> valuesJson)
    {
        var fields = OrganizationUnitFields(definition);
        if (fields.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        var ids = new List<Guid>();
        foreach (var json in valuesJson)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                continue;
            }

            var values = JsonSerializer.Deserialize<Dictionary<string, object?>>(json);
            if (values == null)
            {
                continue;
            }

            foreach (var field in fields)
            {
                if (values.TryGetValue(field.Name, out var raw))
                {
                    ids.AddRange(ReadIds(raw));
                }
            }
        }

        return await GetLabelsAsync(ids);
    }

    public static bool IsOrganizationUnitField(FormFieldType fieldType) =>
        fieldType is FormFieldType.OrganizationUnitLookup or FormFieldType.OrganizationUnitsLookup;

    public static string Join(IEnumerable<Guid> ids, IReadOnlyDictionary<Guid, string> labels) =>
        string.Join(", ", ids.Select(id => labels.TryGetValue(id, out var name) ? name : id.ToString()));

    public static IReadOnlyList<Guid> ReadIds(object? raw)
    {
        if (raw is null)
        {
            return [];
        }

        if (raw is Guid guid)
        {
            return guid == Guid.Empty ? [] : [guid];
        }

        if (raw is string text)
        {
            return Parse(text);
        }

        if (raw is JsonElement json)
        {
            return ReadJson(json);
        }

        if (raw is System.Collections.IEnumerable items)
        {
            return items.Cast<object?>().SelectMany(ReadIds).Distinct().ToArray();
        }

        return Parse(raw.ToString());
    }

    private async Task<IReadOnlyDictionary<Guid, string>> GetLabelsAsync(IEnumerable<Guid> ids)
    {
        var distinct = ids.Where(id => id != Guid.Empty).Distinct().ToArray();
        var labels = new Dictionary<Guid, string>(distinct.Length);
        if (distinct.Length == 0)
        {
            return labels;
        }

        var missing = _localizer[NotFoundKey].Value;
        foreach (var batch in distinct.Chunk(BatchSize))
        {
            var found = await _organizationUnits.GetListAsync(batch, includeDetails: false);
            var names = found.ToDictionary(unit => unit.Id, unit => unit.DisplayName);
            foreach (var id in batch)
            {
                labels[id] = names.TryGetValue(id, out var name) && !string.IsNullOrWhiteSpace(name)
                    ? name
                    : missing;
            }
        }

        return labels;
    }

    private static List<FormField> OrganizationUnitFields(FormDefinition definition) =>
        definition.Fields.Where(field => IsOrganizationUnitField(field.FieldType)).ToList();

    private static IReadOnlyList<Guid> ReadJson(JsonElement json)
    {
        if (json.ValueKind == JsonValueKind.Array)
        {
            return json.EnumerateArray().SelectMany(item => ReadJson(item)).Distinct().ToArray();
        }

        if (json.ValueKind == JsonValueKind.String)
        {
            return Parse(json.GetString());
        }

        return [];
    }

    private static IReadOnlyList<Guid> Parse(string? text) =>
        Guid.TryParse(text, out var id) && id != Guid.Empty ? [id] : [];
}
