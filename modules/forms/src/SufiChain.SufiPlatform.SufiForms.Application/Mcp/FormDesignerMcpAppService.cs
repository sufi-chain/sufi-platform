using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using SufiChain.SufiPlatform.Application.Services;
using SufiChain.SufiPlatform.SufiAI;
using SufiChain.SufiPlatform.SufiForms.Hooshvare;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using SufiChain.SufiPlatform.SufiForms.Forms.Dtos;
using SufiChain.SufiPlatform.SufiForms.Permissions;
using Volo.Abp;

namespace SufiChain.SufiPlatform.SufiForms.Mcp;

[Authorize(SufiFormsPermissions.Forms.Default)]
public class FormDesignerMcpAppService : SufiApplicationService
{
    private readonly IFormDefinitionAppService _forms;
    private readonly ILogger<FormDesignerMcpAppService> _diagnostics;

    public FormDesignerMcpAppService(IFormDefinitionAppService forms,
        ILogger<FormDesignerMcpAppService>? diagnostics = null)
    {
        _forms = forms;
        _diagnostics = diagnostics ?? NullLogger<FormDesignerMcpAppService>.Instance;
    }

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.DesignerCatalog,
        "Read before designing a form. Returns all supported field types, numeric enum values, layout and indexing flags, and the actual options schema.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual Task<object> GetDesignerCatalogAsync() => Task.FromResult<object>(new
    {
        MaxFields = 200,
        FieldTypes = Enum.GetValues<FormFieldType>().Select(type => new
        {
            Name = type.ToString(), Value = (int)type,
            IsLayout = (int)type >= 200,
            IsIndexable = FormField.IsIndexableType(type),
            NeedsChoices = FormFieldOptionsJson.NeedsChoiceOptions(type),
            SupportsNumericBounds = FormFieldOptionsJson.NeedsNumericBounds(type),
            SupportsTextConstraints = FormFieldOptionsJson.NeedsTextConstraints(type)
        }).ToList(),
        Options = new { placeholder = "text", helpText = "text", maxLength = "integer",
            pattern = "regex", min = "number", max = "number", step = "number", rows = "integer",
            maxStars = "integer", defaultCurrencyCode = "ISO currency", percentageAsFraction = "boolean",
            language = "code language", parentFieldName = "existing field name", entityType = "registered entity type",
            formKey = "existing form key", accept = "file MIME types/extensions", consentLabel = "text",
            options = new[] { new { key = "stable choice value", label = "localized label", color = "optional color" } } },
        Rules = "OptionsJson is a JSON object string with the listed camelCase properties. Fields are ordered by array position. " +
            "Use unique stable field names. Omit field Id for new forms; the server assigns new field IDs and ignores supplied IDs on create. Preserve existing field IDs only when editing. " +
            "Layout fields do not store values. Jalali dates store Gregorian ISO values. " +
            "Do not invent lookup IDs, conditional visibility, calculations, branching, nested item schemas, validationJson or itemFieldsJson: these are not supported by the definition DTO. " +
            "Keep drafts unpublished. Records, data import/export and CMS embedding are separate workflows.",
        RendererLimitations = new[]
        {
            "Enum membership means schema support, not a dedicated widget. Public rendering has fewer specialized editors than admin rendering; unsupported widgets fall back to a text input.",
            "Section, Divider, HelpText and PageBreak have simple visual rendering. WizardStep renders a step heading. Columns stores a column count of 1 to 4.",
            "File/Image/Document fields use file item ID references in the admin editor; Files/Images use reference lists. Do not promise an upload picker or a signature pad.",
            "Admin Radio, Autocomplete and Likert use a select control; Ranking uses checkboxes. Matrix and CascadingSelect have no specialized matrix/cascade widget.",
            "Admin object lists and dictionaries use JSON text. Do not promise nested repeating field editors. Geo and media types may use text fallbacks.",
            "Record validation checks required presence and broad value types. It does not read OptionsJson to enforce regex, min/max, maxLength, choice membership or accept rules. Some editors use these as UI constraints only. Do not promise server-enforced validation for them."
        }
    });

    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.GetDefinition,
        "Loads the complete current definition, including draft fields and IDs, before editing. Preserve every unaffected field and its ID.", ReadOnly = true, Effect = AgentActionEffect.Read)]
    public virtual Task<FormDefinitionDto> GetDefinitionAsync(Guid id) => _forms.GetAsync(id);

    [Authorize(SufiFormsPermissions.Forms.Create)]
    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.CreateDefinition,
        "Builds one draft form from an approved proposal. Only available inside the confirmed Form Creator build endpoint. Supply the complete definition. Omit field Id: all fields are new and IDs are server-generated; supplied IDs are ignored. Never publish.", Effect = AgentActionEffect.Write)]
    public virtual Task<object> CreateDefinitionAsync(CreateUpdateFormDefinitionDto input)
    {
        ValidateDefinition(input, isCreate: true);
        var suppliedIdCount = input.Fields.Count(f => f.Id.HasValue);
        if (suppliedIdCount > 0)
        {
            // Creation always makes new fields; model-supplied identifiers cannot select
            // existing fields or override the IDs generated by the persistence service.
            foreach (var field in input.Fields) field.Id = null;
            _diagnostics.LogInformation("Form Creator ignored supplied field IDs on create. FieldCount={FieldCount}, SuppliedIdCount={SuppliedIdCount}",
                input.Fields.Count, suppliedIdCount);
        }
        FormCreatorBuildScope.Stage(null, input);
        return Task.FromResult<object>(new { Status = "staged", input.Key });
    }

    [Authorize(SufiFormsPermissions.Forms.Edit)]
    [SufiAiMcpTool(SufiFormsHooshvareKeys.Tools.UpdateDefinition,
        "Builds an edit to the exact confirmed draft. Get its current definition first. Send all fields with existing IDs; omitted fields are removed. Published/archived forms and field type/key changes are rejected.", Effect = AgentActionEffect.Write)]
    public virtual async Task<object> UpdateDefinitionAsync(Guid id, CreateUpdateFormDefinitionDto input)
    {
        ValidateDefinition(input);
        var current = await _forms.GetAsync(id);
        if (current.PublishState != FormPublishState.Draft)
            throw new BusinessException("SufiForms:CreatorDraftOnly");
        if (!string.Equals(current.Key, input.Key, StringComparison.Ordinal))
            throw InvalidDefinition("DefinitionKeyChanged");
        foreach (var field in input.Fields.Where(f => f.Id.HasValue))
        {
            var existing = current.Fields.SingleOrDefault(f => f.Id == field.Id);
            if (existing == null || existing.FieldType != field.FieldType || existing.Name != field.Name)
                throw InvalidDefinition("ExistingFieldMissingOrNameOrTypeChanged", input.Fields.IndexOf(field));
        }
        FormCreatorBuildScope.Stage(id, input);
        return new { Status = "staged", current.Id, input.Key };
    }

    private void ValidateDefinition(CreateUpdateFormDefinitionDto input, bool isCreate = false)
    {
        _diagnostics.LogDebug("Validating Form Creator definition. FieldCount={FieldCount}", input?.Fields?.Count);
        if (input == null) throw InvalidDefinition("MissingDefinition");
        ValidateAnnotations(input);
        if (input.Fields == null) throw InvalidDefinition("MissingFields");
        if (input.Fields.Count == 0 || input.Fields.Count > 200) throw InvalidDefinition("FieldCountOutside1To200");
        if (input.Fields.Any(f => f == null)) throw InvalidDefinition("NullField", input.Fields.FindIndex(f => f == null));
        if (!input.Fields.Any(f => (int)f.FieldType < 200)) throw InvalidDefinition("NoValueField");
        var names = new HashSet<string?>(StringComparer.OrdinalIgnoreCase);
        var ids = new HashSet<Guid>();
        for (var index = 0; index < input.Fields.Count; index++)
        {
            var field = input.Fields[index];
            _diagnostics.LogDebug("Validating Form Creator field. FieldIndex={FieldIndex}, FieldType={FieldType}, IsRequired={IsRequired}, IsIndexable={IsIndexable}, OptionsLength={OptionsLength}",
                index, (int)field.FieldType, field.IsRequired, field.IsIndexable, field.OptionsJson?.Length ?? 0);
            if (!names.Add(field.Name?.Trim())) throw InvalidDefinition("DuplicateFieldName", index);
            if (!isCreate && field.Id.HasValue && !ids.Add(field.Id.Value)) throw InvalidDefinition("DuplicateFieldId", index);
            ValidateAnnotations(field, index);
            if (!Enum.IsDefined(field.FieldType)) throw InvalidDefinition("UndefinedFieldType", index);
            if (string.IsNullOrWhiteSpace(field.Name)) throw InvalidDefinition("BlankFieldName", index);
            if (field.IsIndexable && !FormField.IsIndexableType(field.FieldType)) throw InvalidDefinition("FieldTypeNotIndexable", index);
            if ((int)field.FieldType >= 200 && (field.IsRequired || field.IsIndexable)) throw InvalidDefinition("LayoutFieldRequiredOrIndexable", index);
            if (!string.IsNullOrWhiteSpace(field.OptionsJson))
            {
                try
                {
                    using var json = JsonDocument.Parse(field.OptionsJson);
                    if (json.RootElement.ValueKind != JsonValueKind.Object) throw InvalidDefinition("OptionsMustBeObject", index);
                    JsonSerializer.Deserialize<FormFieldOptionsDto>(field.OptionsJson,
                        new JsonSerializerOptions { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow });
                }
                catch (JsonException exception)
                {
                    // JSON exception messages and paths can contain user-supplied content.
                    _diagnostics.LogWarning("Form Creator options JSON rejected. FieldIndex={FieldIndex}, LineNumber={LineNumber}, BytePositionInLine={BytePositionInLine}",
                        index, exception.LineNumber, exception.BytePositionInLine);
                    throw InvalidDefinition("OptionsJsonMalformedOrUnsupportedPropertyOrValue", index);
                }
            }
            var options = FormFieldOptionsJson.Parse(field.OptionsJson);
            if (options.Options == null) throw InvalidDefinition("NullChoices", index);
            if (options.Options.Any(o => o == null || string.IsNullOrWhiteSpace(o.Key) || string.IsNullOrWhiteSpace(o.Label)))
                throw InvalidDefinition("ChoiceMissingKeyOrLabel", index);
            if (options.Options.Select(o => o.Key).Distinct(StringComparer.OrdinalIgnoreCase).Count() != options.Options.Count)
                throw InvalidDefinition("DuplicateChoiceKey", index);
            if (FormFieldOptionsJson.NeedsChoiceOptions(field.FieldType) && options.Options.Count == 0)
                throw InvalidDefinition("ChoiceFieldRequiresOptions", index);
            if (options.Min.HasValue && options.Max.HasValue && options.Min > options.Max) throw InvalidDefinition("MinGreaterThanMax", index);
            if (options.Step <= 0) throw InvalidDefinition("StepMustBePositive", index);
            if (options.MaxLength <= 0) throw InvalidDefinition("MaxLengthMustBePositive", index);
            if (options.Rows <= 0) throw InvalidDefinition("RowsMustBePositive", index);
            if (options.MaxStars <= 0) throw InvalidDefinition("MaxStarsMustBePositive", index);
        }
        _diagnostics.LogDebug("Form Creator definition validation passed. FieldCount={FieldCount}", input.Fields.Count);
    }

    private void ValidateAnnotations(object value, int? fieldIndex = null)
    {
        try
        {
            Validator.ValidateObject(value, new ValidationContext(value), true);
        }
        catch (ValidationException exception)
        {
            _diagnostics.LogWarning("Form Creator annotation validation failed. FieldIndex={FieldIndex}, Members={Members}",
                fieldIndex, string.Join(",", exception.ValidationResult?.MemberNames ?? Array.Empty<string>()));
            throw;
        }
    }

    private BusinessException InvalidDefinition(string rule, int? fieldIndex = null)
    {
        _diagnostics.LogWarning("Form Creator definition rejected. Code={Code}, Rule={Rule}, FieldIndex={FieldIndex}",
            "SufiForms:CreatorInvalidDefinition", rule, fieldIndex);
        var exception = new BusinessException("SufiForms:CreatorInvalidDefinition");
        exception.Data["ValidationRule"] = rule;
        if (fieldIndex.HasValue) exception.Data["FieldIndex"] = fieldIndex.Value;
        return exception;
    }
}
