using System.Text.Json;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Volo.Abp;
using Volo.Abp.Domain.Services;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Domain service responsible for creating and updating <see cref="FormRecord"/> aggregates.
/// Validates the <c>Values</c> dictionary against all field types defined in the <see cref="FormDefinition"/>.
/// Does NOT inject <c>ICurrentUser</c> — pass user id from the application layer.
/// </summary>
public class FormRecordManager : DomainService
{
    /// <summary>
    /// Creates a new <see cref="FormRecord"/> after validating values against the published definition.
    /// Throws <see cref="BusinessException"/> for missing required fields or type mismatches.
    /// </summary>
    public virtual Task<FormRecord> CreateAsync(
        FormDefinition definition,
        Dictionary<string, object?> values,
        Guid? tenantId = null,
        string? sourceModule = null,
        string? externalReference = null,
        Guid? workflowInstanceId = null,
        Guid? chatSessionId = null)
    {
        EnsurePublished(definition);
        ValidateValues(definition, values);

        var valuesJson = SerializeValues(values);

        var record = new FormRecord(
            GuidGenerator.Create(),
            tenantId,
            definition.Id,
            definition.Key,
            definition.SchemaVersion,
            valuesJson);

        record.SetSourceModule(sourceModule)
              .SetExternalReference(externalReference)
              .SetWorkflowInstanceId(workflowInstanceId)
              .SetChatSessionId(chatSessionId);

        return Task.FromResult(record);
    }

    /// <summary>
    /// Updates the values of an existing <see cref="FormRecord"/> after validation.
    /// </summary>
    public virtual Task UpdateAsync(
        FormRecord record,
        FormDefinition definition,
        Dictionary<string, object?> values)
    {
        EnsurePublished(definition);
        ValidateValues(definition, values);

        record.SetValues(SerializeValues(values));
        return Task.CompletedTask;
    }

    // ── Internal helpers ─────────────────────────────────────────

    protected virtual void EnsurePublished(FormDefinition definition)
    {
        if (definition.PublishState == FormPublishState.Draft)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionNotPublished)
                .WithData("formKey", definition.Key);
        }

        if (definition.PublishState == FormPublishState.Archived)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionArchived)
                .WithData("formKey", definition.Key);
        }

        if (!definition.IsActive)
        {
            throw new BusinessException(SufiFormsErrorCodes.FormDefinitionInactive)
                .WithData("formKey", definition.Key);
        }
    }

    /// <summary>
    /// Validates <paramref name="values"/> against the field schema of <paramref name="definition"/>.
    /// Layout-only fields (Section, Divider, …) are skipped.
    /// </summary>
    protected virtual void ValidateValues(FormDefinition definition, Dictionary<string, object?> values)
    {
        var path = FormChatIntakeWalker.EvaluateSubmission(definition, FormChatIntakeWalker.ToTextValues(values));
        foreach (var field in definition.Fields)
        {
            if (IsLayoutType(field.FieldType))
            {
                continue;
            }

            var hasValue = values.TryGetValue(field.Name, out var rawValue) && rawValue != null;
            if (!path.IncludedFieldNames.Contains(field.Name))
            {
                if (field.IsRequired &&
                    string.Equals(path.MissingRequiredField, field.Name, StringComparison.OrdinalIgnoreCase) &&
                    !hasValue)
                {
                    throw new BusinessException(SufiFormsErrorCodes.FormRecordRequiredFieldMissing)
                        .WithData("field", field.Name);
                }

                continue;
            }

            if (field.IsRequired && !hasValue)
            {
                throw new BusinessException(SufiFormsErrorCodes.FormRecordRequiredFieldMissing)
                    .WithData("field", field.Name);
            }

            if (!hasValue)
            {
                continue;
            }

            ValidateFieldValue(field, rawValue!);
        }
    }

    protected virtual void ValidateFieldValue(FormField field, object rawValue)
    {
        // Type coercion checks — the application layer deserializes JSON and passes CLR objects.
        // Light validation; deeper schema validation lives in Application layer (FormRecordValuesValidator).
        switch (field.FieldType)
        {
            case FormFieldType.Integer:
                if (!IsNumeric(rawValue))
                {
                    ThrowTypeMismatch(field, "integer");
                }

                break;

            case FormFieldType.Decimal:
            case FormFieldType.Percentage:
            case FormFieldType.Slider:
            case FormFieldType.Rating:
            case FormFieldType.Progress:
            case FormFieldType.Currency: // { amount, currencyCode } — allow dict or numeric for amount
                if (field.FieldType != FormFieldType.Currency && !IsNumeric(rawValue))
                {
                    ThrowTypeMismatch(field, "number");
                }

                break;

            case FormFieldType.Boolean:
            case FormFieldType.Checkbox:
            case FormFieldType.Switch:
            case FormFieldType.Consent:
                if (rawValue is not bool)
                {
                    ThrowTypeMismatch(field, "boolean");
                }

                break;

            case FormFieldType.UserLookup:
            case FormFieldType.OrganizationUnitLookup:
            case FormFieldType.RoleLookup:
                if (!IsGuid(rawValue))
                {
                    ThrowTypeMismatch(field, "Guid");
                }

                break;

            // Lists and dicts: accept IEnumerable / IDictionary — deeper validation in AppService.
            // Complex types (Address, Geo, Currency, etc.): accept non-null.
        }
    }

    private static bool IsLayoutType(FormFieldType type) => type switch
    {
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
            or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns => true,
        _ => false
    };

    private static bool IsNumeric(object value) =>
        value is int or long or float or double or decimal or short or byte
        || (value is string s && double.TryParse(s, out _));

    private static bool IsGuid(object value) =>
        value is Guid
        || (value is string s && Guid.TryParse(s, out _));

    private static void ThrowTypeMismatch(FormField field, string expected) =>
        throw new BusinessException(SufiFormsErrorCodes.FormRecordFieldTypeMismatch)
            .WithData("field", field.Name)
            .WithData("expected", expected);

    protected virtual string SerializeValues(Dictionary<string, object?> values) =>
        JsonSerializer.Serialize(values);
}
