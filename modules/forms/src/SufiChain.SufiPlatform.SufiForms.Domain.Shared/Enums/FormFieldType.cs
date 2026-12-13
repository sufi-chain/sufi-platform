namespace SufiChain.SufiPlatform.SufiForms.Enums;

/// <summary>
/// All supported form field types.  Indexable scalars produce a column in <c>FormRecordIndex</c>.
/// Layout types (Section, Divider, …) are not stored in <c>FormRecord.Values</c>.
/// </summary>
public enum FormFieldType
{
    // ──────────────────────────────────────────────────────────────
    // A. Text and content
    // ──────────────────────────────────────────────────────────────

    /// <summary>Single-line text; string; indexable. Options: MaxLength, Pattern.</summary>
    Text = 1,

    /// <summary>Multi-line text; string; not indexable.</summary>
    TextArea = 2,

    /// <summary>HTML rich text (sanitized); string; not indexable.</summary>
    RichText = 3,

    /// <summary>Raw HTML with sanitizer policy; string; not indexable.</summary>
    Html = 4,

    /// <summary>Markdown source; string; not indexable.</summary>
    Markdown = 5,

    /// <summary>Source code; string; not indexable. Options: Language.</summary>
    Code = 6,

    /// <summary>JSON blob with optional JSON Schema validation; JSON; not indexable.</summary>
    Json = 7,

    /// <summary>Hex color string; not indexable.</summary>
    Color = 8,

    /// <summary>Masked password string; not indexable; excluded from export by default.</summary>
    Password = 9,

    /// <summary>Scalar JSON value; conditionally indexable if scalar; not shown in UI.</summary>
    Hidden = 10,

    /// <summary>Display-only static text; string; not indexable.</summary>
    ReadOnlyText = 11,

    // ──────────────────────────────────────────────────────────────
    // B. Numbers and measures
    // ──────────────────────────────────────────────────────────────

    /// <summary>64-bit integer; indexable.</summary>
    Integer = 20,

    /// <summary>Decimal number with optional precision/scale; indexable.</summary>
    Decimal = 21,

    /// <summary>Currency value: { amount, currencyCode }; amount indexable. ISO 4217.</summary>
    Currency = 22,

    /// <summary>Percentage 0–100 or 0–1; number; indexable.</summary>
    Percentage = 23,

    /// <summary>Numeric slider with min/max/step; number; indexable.</summary>
    Slider = 24,

    /// <summary>Star rating 1–N; number; indexable.</summary>
    Rating = 25,

    /// <summary>Progress 0–100; number; indexable.</summary>
    Progress = 26,

    /// <summary>Numeric range { from, to }; not indexable.</summary>
    NumericRange = 27,

    // ──────────────────────────────────────────────────────────────
    // C. Boolean
    // ──────────────────────────────────────────────────────────────

    /// <summary>Boolean; indexable.</summary>
    Boolean = 30,

    /// <summary>Boolean checkbox UI variant; indexable.</summary>
    Checkbox = 31,

    /// <summary>Boolean toggle switch; indexable.</summary>
    Switch = 32,

    /// <summary>Nullable boolean (true/false/null); indexable.</summary>
    TriState = 33,

    /// <summary>Consent checkbox that must be true to submit; indexable.</summary>
    Consent = 34,

    // ──────────────────────────────────────────────────────────────
    // D. Date and time (Gregorian + Jalali)
    // ──────────────────────────────────────────────────────────────

    /// <summary>ISO date string; indexable.</summary>
    Date = 40,

    /// <summary>ISO datetime string; indexable.</summary>
    DateTime = 41,

    /// <summary>Time string (HH:mm or HH:mm:ss); indexable.</summary>
    Time = 42,

    /// <summary>Date range { from, to }; not indexable.</summary>
    DateRange = 43,

    /// <summary>DateTime range { from, to }; not indexable.</summary>
    DateTimeRange = 44,

    /// <summary>Year-month string YYYY-MM; indexable.</summary>
    MonthYear = 45,

    /// <summary>4-digit year integer; indexable.</summary>
    Year = 46,

    /// <summary>ISO week string (e.g. 2024-W03); indexable.</summary>
    Week = 47,

    /// <summary>ISO-8601 duration or seconds integer; indexable.</summary>
    Duration = 48,

    /// <summary>IANA time-zone id; string; indexable.</summary>
    TimeZone = 49,

    /// <summary>Jalali date shown in UI but stored as Gregorian ISO date; indexable.</summary>
    JalaliDate = 50,

    /// <summary>Jalali datetime UI; stored as Gregorian ISO datetime; indexable.</summary>
    JalaliDateTime = 51,

    /// <summary>Jalali date range; stored as Gregorian ISO { from, to }; not indexable.</summary>
    JalaliDateRange = 52,

    // ──────────────────────────────────────────────────────────────
    // E. Contact and locale formats
    // ──────────────────────────────────────────────────────────────

    /// <summary>Email address string; indexable.</summary>
    Email = 60,

    /// <summary>List of email addresses string[]; not indexable.</summary>
    EmailList = 61,

    /// <summary>Phone number E.164 preferred; indexable.</summary>
    Phone = 62,

    /// <summary>List of phone numbers string[]; not indexable.</summary>
    PhoneList = 63,

    /// <summary>URL string; indexable.</summary>
    Url = 64,

    /// <summary>List of URLs string[]; not indexable.</summary>
    UrlList = 65,

    /// <summary>IP address string; indexable.</summary>
    IpAddress = 66,

    /// <summary>Iranian national code with check-digit validation; string; indexable.</summary>
    NationalCode = 67,

    /// <summary>IBAN/Sheba account number; string; indexable.</summary>
    Iban = 68,

    /// <summary>Postal code string; indexable.</summary>
    PostalCode = 69,

    /// <summary>ISO alpha-2 country code; indexable.</summary>
    Country = 70,

    /// <summary>BCP 47 culture name (e.g. fa-IR); indexable.</summary>
    Culture = 71,

    /// <summary>Structured address: line1, line2?, city, state?, postalCode?, country; not indexable.</summary>
    Address = 72,

    // ──────────────────────────────────────────────────────────────
    // F. Choice / static options
    // ──────────────────────────────────────────────────────────────

    /// <summary>Single select from static option list; string key; indexable.</summary>
    Select = 80,

    /// <summary>Multi-select from static option list; string[]; not indexable.</summary>
    MultiSelect = 81,

    /// <summary>Radio button single select; string; indexable.</summary>
    Radio = 82,

    /// <summary>Checkbox group multi-select; string[]; not indexable.</summary>
    CheckboxGroup = 83,

    /// <summary>Autocomplete single-select; string; indexable.</summary>
    Autocomplete = 84,

    /// <summary>Cascading select depending on a parent field; indexable.</summary>
    CascadingSelect = 85,

    /// <summary>Status with colored option display; string key; indexable.</summary>
    Status = 86,

    /// <summary>Priority field; string or int; indexable.</summary>
    Priority = 87,

    /// <summary>Ordered ranking of items; string[]; not indexable.</summary>
    Ranking = 88,

    /// <summary>Likert scale; int or string; indexable.</summary>
    Likert = 89,

    /// <summary>Matrix of row→column selections; { [rowKey]: colKey }; not indexable.</summary>
    Matrix = 90,

    // ──────────────────────────────────────────────────────────────
    // G. Platform lookups
    // ──────────────────────────────────────────────────────────────

    /// <summary>Single user lookup; Guid; indexable.</summary>
    UserLookup = 100,

    /// <summary>Multiple users lookup; Guid[]; not indexable.</summary>
    UsersLookup = 101,

    /// <summary>Single organization unit lookup; Guid; indexable.</summary>
    OrganizationUnitLookup = 102,

    /// <summary>Multiple organization units lookup; Guid[]; not indexable.</summary>
    OrganizationUnitsLookup = 103,

    /// <summary>Single role lookup; Guid; indexable.</summary>
    RoleLookup = 104,

    /// <summary>Multiple roles lookup; Guid[]; not indexable.</summary>
    RolesLookup = 105,

    /// <summary>Generic entity lookup: { entityType, id }; indexable (id column).</summary>
    EntityLookup = 106,

    /// <summary>Multiple entity lookups; array; not indexable.</summary>
    EntityLookups = 107,

    /// <summary>FormRecord cross-reference: { formKey, recordId }; indexable.</summary>
    FormRecordLookup = 108,

    /// <summary>Multiple FormRecord cross-references; array; not indexable.</summary>
    FormRecordLookups = 109,

    /// <summary>Single tag via TagLink; indexable (TagLink).</summary>
    Tag = 110,

    /// <summary>Multiple tags via TagLink; indexable (TagLink).</summary>
    Tags = 111,

    // ──────────────────────────────────────────────────────────────
    // H. Files / media / capture
    // ──────────────────────────────────────────────────────────────

    /// <summary>Single file via FileManager; Guid FileItemId; not indexable.</summary>
    File = 120,

    /// <summary>Multiple files; Guid[]; not indexable.</summary>
    Files = 121,

    /// <summary>Single image via FileManager; Guid; not indexable.</summary>
    Image = 122,

    /// <summary>Multiple images; Guid[]; not indexable.</summary>
    Images = 123,

    /// <summary>Document with MIME allowlist; Guid; not indexable.</summary>
    Document = 124,

    /// <summary>Video file; Guid; not indexable.</summary>
    Video = 125,

    /// <summary>Audio file; Guid; not indexable.</summary>
    Audio = 126,

    /// <summary>Signature pad output stored as image; Guid; not indexable.</summary>
    Signature = 127,

    /// <summary>Barcode string; indexable.</summary>
    Barcode = 128,

    /// <summary>QR code data string; indexable.</summary>
    QrCode = 129,

    // ──────────────────────────────────────────────────────────────
    // I. Typed lists
    // ──────────────────────────────────────────────────────────────

    /// <summary>String chip list; string[]; not indexable.</summary>
    StringList = 140,

    /// <summary>Integer list; number[]; not indexable.</summary>
    IntegerList = 141,

    /// <summary>Decimal list; number[]; not indexable.</summary>
    DecimalList = 142,

    /// <summary>Guid list; Guid[]; not indexable.</summary>
    GuidList = 143,

    /// <summary>ISO date list; ISO date[]; not indexable.</summary>
    DateList = 144,

    /// <summary>Object list with nested ItemFields (no nested lists/dicts in v1); not indexable.</summary>
    ObjectList = 145,

    // ──────────────────────────────────────────────────────────────
    // J. Typed dictionaries
    // ──────────────────────────────────────────────────────────────

    /// <summary>Map of string→string; not indexable.</summary>
    StringDictionary = 160,

    /// <summary>Map of string→int; not indexable.</summary>
    IntegerDictionary = 161,

    /// <summary>Map of string→decimal; not indexable.</summary>
    DecimalDictionary = 162,

    /// <summary>Map of string→bool; not indexable.</summary>
    BooleanDictionary = 163,

    /// <summary>Map of string→Guid; not indexable.</summary>
    GuidDictionary = 164,

    /// <summary>Localized string: map of culture→string; not indexable.</summary>
    LocalizedString = 165,

    /// <summary>Map of string→object with nested ItemFields; not indexable.</summary>
    ObjectDictionary = 166,

    // ──────────────────────────────────────────────────────────────
    // K. Geo
    // ──────────────────────────────────────────────────────────────

    /// <summary>Geographic point { lat, lng }; not indexable.</summary>
    GeoPoint = 180,

    /// <summary>Geographic bounding box { north, south, east, west }; not indexable.</summary>
    GeoBoundingBox = 181,

    // ──────────────────────────────────────────────────────────────
    // L. Layout / wizard (not stored in FormRecord.Values)
    // ──────────────────────────────────────────────────────────────

    /// <summary>Section grouping; layout-only; not stored in Values.</summary>
    Section = 200,

    /// <summary>Horizontal divider; layout-only; not stored in Values.</summary>
    Divider = 201,

    /// <summary>Localized static help text block; layout-only; not stored in Values.</summary>
    HelpText = 202,

    /// <summary>Multi-step page break; layout-only; not stored in Values.</summary>
    PageBreak = 203,

    /// <summary>Named wizard step; layout-only; not stored in Values.</summary>
    WizardStep = 204,

    /// <summary>Column layout hint; layout-only; not stored in Values.</summary>
    Columns = 205
}
