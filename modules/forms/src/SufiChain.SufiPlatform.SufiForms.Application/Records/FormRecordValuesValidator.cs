using System.Text.Json;
using SufiChain.SufiPlatform.SufiForms.Enums;
using SufiChain.SufiPlatform.SufiForms.Forms;
using Volo.Abp;
using Volo.Abp.DependencyInjection;

namespace SufiChain.SufiPlatform.SufiForms.Records;

/// <summary>
/// Application-layer validator that performs deep validation of form record values
/// against the full field type catalog.  Complements the lightweight domain-level check in
/// <c>FormRecordManager.ValidateValues</c>.
/// </summary>
public class FormRecordValuesValidator : ITransientDependency
{
    /// <summary>
    /// Validates <paramref name="values"/> against all fields in <paramref name="definition"/>.
    /// Throws <see cref="BusinessException"/> on the first validation failure.
    /// </summary>
    public virtual void Validate(FormDefinition definition, Dictionary<string, object?> values)
    {
        var path = FormChatIntakeWalker.EvaluateSubmission(definition, FormChatIntakeWalker.ToTextValues(values));
        foreach (var field in definition.Fields)
        {
            if (IsLayoutField(field.FieldType))
            {
                continue;
            }

            var hasValue = values.TryGetValue(field.Name, out var raw) && raw != null;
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

            ValidateFieldValue(field, raw!, values);
        }
    }

    protected virtual void ValidateFieldValue(FormField field, object raw, Dictionary<string, object?> allValues)
    {
        switch (field.FieldType)
        {
            // ── A. Text ──────────────────────────────────────────────────────────
            case FormFieldType.Text:
            case FormFieldType.TextArea:
            case FormFieldType.RichText:
            case FormFieldType.Html:
            case FormFieldType.Markdown:
            case FormFieldType.Code:
            case FormFieldType.Color:
            case FormFieldType.Password:
            case FormFieldType.ReadOnlyText:
                EnsureString(field, raw);
                break;

            case FormFieldType.Json:
                EnsureValidJson(field, raw);
                break;

            case FormFieldType.Hidden:
                // scalar or JSON — accept non-null
                break;

            // ── B. Numbers ───────────────────────────────────────────────────────
            case FormFieldType.Integer:
            case FormFieldType.Year:
                EnsureInteger(field, raw);
                break;

            case FormFieldType.Decimal:
            case FormFieldType.Percentage:
            case FormFieldType.Slider:
            case FormFieldType.Rating:
            case FormFieldType.Progress:
                EnsureNumeric(field, raw);
                break;

            case FormFieldType.Currency:
                // { amount: number, currencyCode: string }
                EnsureDictionary(field, raw, requiredKeys: new[] { "amount", "currencyCode" });
                break;

            case FormFieldType.NumericRange:
                // { from: number, to: number }
                EnsureDictionary(field, raw, requiredKeys: new[] { "from", "to" });
                break;

            // ── C. Boolean ───────────────────────────────────────────────────────
            case FormFieldType.Boolean:
            case FormFieldType.Checkbox:
            case FormFieldType.Switch:
            case FormFieldType.Consent:
                EnsureBoolean(field, raw);
                break;

            case FormFieldType.TriState:
                // nullable bool — null already handled above, so just ensure bool if present
                if (raw is not bool)
                {
                    ThrowMismatch(field, "boolean");
                }

                break;

            // ── D. Date & time ───────────────────────────────────────────────────
            case FormFieldType.Date:
            case FormFieldType.JalaliDate:
            case FormFieldType.MonthYear:
            case FormFieldType.Week:
                EnsureString(field, raw);
                break;

            case FormFieldType.DateTime:
            case FormFieldType.JalaliDateTime:
            case FormFieldType.Time:
            case FormFieldType.Duration:
            case FormFieldType.TimeZone:
                EnsureString(field, raw);
                break;

            case FormFieldType.DateRange:
            case FormFieldType.DateTimeRange:
            case FormFieldType.JalaliDateRange:
                EnsureDictionary(field, raw, requiredKeys: new[] { "from", "to" });
                break;

            // ── E. Contact ───────────────────────────────────────────────────────
            case FormFieldType.Email:
            case FormFieldType.Phone:
            case FormFieldType.Url:
            case FormFieldType.IpAddress:
            case FormFieldType.NationalCode:
            case FormFieldType.Iban:
            case FormFieldType.PostalCode:
            case FormFieldType.Country:
            case FormFieldType.Culture:
                EnsureString(field, raw);
                break;

            case FormFieldType.EmailList:
            case FormFieldType.PhoneList:
            case FormFieldType.UrlList:
                EnsureList(field, raw);
                break;

            case FormFieldType.Address:
                // { line1, city, country } at minimum
                EnsureDictionary(field, raw);
                break;

            // ── F. Choice ────────────────────────────────────────────────────────
            case FormFieldType.Select:
            case FormFieldType.Radio:
            case FormFieldType.Autocomplete:
            case FormFieldType.CascadingSelect:
            case FormFieldType.Status:
            case FormFieldType.Priority:
            case FormFieldType.Likert:
                EnsureString(field, raw);
                break;

            case FormFieldType.MultiSelect:
            case FormFieldType.CheckboxGroup:
            case FormFieldType.Ranking:
                EnsureList(field, raw);
                break;

            case FormFieldType.Matrix:
                EnsureDictionary(field, raw);
                break;

            // ── G. Platform lookups ──────────────────────────────────────────────
            case FormFieldType.UserLookup:
            case FormFieldType.OrganizationUnitLookup:
            case FormFieldType.RoleLookup:
                EnsureGuid(field, raw);
                break;

            case FormFieldType.UsersLookup:
            case FormFieldType.OrganizationUnitsLookup:
            case FormFieldType.RolesLookup:
                EnsureList(field, raw);
                break;

            case FormFieldType.EntityLookup:
            case FormFieldType.FormRecordLookup:
                EnsureDictionary(field, raw);
                break;

            case FormFieldType.EntityLookups:
            case FormFieldType.FormRecordLookups:
                EnsureList(field, raw);
                break;

            case FormFieldType.Tag:
                // TagLink — allow Guid or dict { tagId, tagName }
                break;

            case FormFieldType.Tags:
                EnsureList(field, raw);
                break;

            // ── H. Files ─────────────────────────────────────────────────────────
            case FormFieldType.File:
            case FormFieldType.Image:
            case FormFieldType.Document:
            case FormFieldType.Video:
            case FormFieldType.Audio:
            case FormFieldType.Signature:
                EnsureGuid(field, raw);
                break;

            case FormFieldType.Files:
            case FormFieldType.Images:
                EnsureList(field, raw);
                break;

            case FormFieldType.Barcode:
            case FormFieldType.QrCode:
                EnsureString(field, raw);
                break;

            // ── I. Typed lists ───────────────────────────────────────────────────
            case FormFieldType.StringList:
            case FormFieldType.IntegerList:
            case FormFieldType.DecimalList:
            case FormFieldType.GuidList:
            case FormFieldType.DateList:
            case FormFieldType.ObjectList:
                EnsureList(field, raw);
                break;

            // ── J. Typed dicts ───────────────────────────────────────────────────
            case FormFieldType.StringDictionary:
            case FormFieldType.IntegerDictionary:
            case FormFieldType.DecimalDictionary:
            case FormFieldType.BooleanDictionary:
            case FormFieldType.GuidDictionary:
            case FormFieldType.LocalizedString:
            case FormFieldType.ObjectDictionary:
                EnsureDictionary(field, raw);
                break;

            // ── K. Geo ───────────────────────────────────────────────────────────
            case FormFieldType.GeoPoint:
                EnsureDictionary(field, raw, requiredKeys: new[] { "lat", "lng" });
                break;

            case FormFieldType.GeoBoundingBox:
                EnsureDictionary(field, raw, requiredKeys: new[] { "north", "south", "east", "west" });
                break;
        }
    }

    private static bool IsLayoutField(FormFieldType type) => type switch
    {
        FormFieldType.Section or FormFieldType.Divider or FormFieldType.HelpText
            or FormFieldType.PageBreak or FormFieldType.WizardStep or FormFieldType.Columns => true,
        _ => false
    };

    private static void EnsureString(FormField field, object raw)
    {
        if (raw is not string)
        {
            ThrowMismatch(field, "string");
        }
    }

    private static void EnsureNumeric(FormField field, object raw)
    {
        if (raw is not (int or long or float or double or decimal or short or byte))
        {
            if (raw is not string s || !double.TryParse(s, out _))
            {
                ThrowMismatch(field, "number");
            }
        }
    }

    private static void EnsureInteger(FormField field, object raw)
    {
        if (raw is not (int or long or short or byte))
        {
            if (raw is not string s || !long.TryParse(s, out _))
            {
                ThrowMismatch(field, "integer");
            }
        }
    }

    private static void EnsureBoolean(FormField field, object raw)
    {
        if (raw is not bool)
        {
            ThrowMismatch(field, "boolean");
        }
    }

    private static void EnsureGuid(FormField field, object raw)
    {
        if (raw is Guid)
        {
            return;
        }

        if (raw is string text && Guid.TryParse(text, out _))
        {
            return;
        }

        if (raw is JsonElement json &&
            json.ValueKind == JsonValueKind.String &&
            Guid.TryParse(json.GetString(), out _))
        {
            return;
        }

        ThrowMismatch(field, "Guid");
    }

    private static void EnsureList(FormField field, object raw)
    {
        if (raw is not System.Collections.IEnumerable || raw is string)
        {
            ThrowMismatch(field, "array");
        }
    }

    private static void EnsureDictionary(FormField field, object raw, string[]? requiredKeys = null)
    {
        if (raw is not System.Collections.IDictionary dict)
        {
            // Accept JsonElement objects (from deserialization)
            if (raw is JsonElement element && element.ValueKind == JsonValueKind.Object)
            {
                return;
            }

            ThrowMismatch(field, "object");
        }
        else if (requiredKeys != null)
        {
            foreach (var key in requiredKeys)
            {
                if (!dict.Contains(key))
                {
                    throw new BusinessException(SufiFormsErrorCodes.FormRecordValuesInvalid)
                        .WithData("field", field.Name)
                        .WithData("missingKey", key);
                }
            }
        }
    }

    private static void EnsureValidJson(FormField field, object raw)
    {
        if (raw is string json)
        {
            try { JsonDocument.Parse(json); return; }
            catch { }
        }

        if (raw is JsonElement)
        {
            return;
        }

        ThrowMismatch(field, "valid JSON string");
    }

    public virtual bool TryValidateField(FormField field, object? value, out string? errorCode)
    {
        try
        {
            if (IsLayoutField(field.FieldType))
            {
                errorCode = SufiFormsErrorCodes.FormRecordFieldTypeMismatch;
                return false;
            }

            if (value is null)
            {
                if (field.IsRequired)
                {
                    errorCode = SufiFormsErrorCodes.FormRecordRequiredFieldMissing;
                    return false;
                }

                errorCode = null;
                return true;
            }

            ValidateFieldValue(field, value, new Dictionary<string, object?> { [field.Name] = value });
            errorCode = null;
            return true;
        }
        catch (BusinessException ex)
        {
            errorCode = ex.Code;
            return false;
        }
    }

    private static void ThrowMismatch(FormField field, string expected) =>
        throw new BusinessException(SufiFormsErrorCodes.FormRecordFieldTypeMismatch)
            .WithData("field", field.Name)
            .WithData("expected", expected);
}
