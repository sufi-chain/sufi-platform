using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Microsoft.Extensions.Localization;
using Shouldly;
using SufiChain.SufiPlatform.Validation;
using SufiChain.SufiPlatform.Validation.Localization;
using Xunit;

namespace SufiChain.SufiPlatform.Localization;

public class ValidationMessageLocalizationTests
{
    [Fact]
    public void Required_field_message_is_Persian_for_fa()
    {
        var previous = CultureInfo.CurrentCulture;
        var previousUi = CultureInfo.CurrentUICulture;
        try
        {
            var fa = CultureInfo.GetCultureInfo("fa");
            CultureInfo.CurrentCulture = fa;
            CultureInfo.CurrentUICulture = fa;
            var message = ValidationMessageTemplates.Format(
                new MapLocalizer(("The {0} field is required.", "فیلد {0} الزامی است.")),
                new RequiredAttribute(),
                "نام");
            message.ShouldBe("فیلد نام الزامی است.");
            message.ShouldNotContain("field is required");
            var userName = ValidationMessageTemplates.Format(
                new MapLocalizer(
                    ("The {0} field is required.", "فیلد {0} الزامی است."),
                    ("Field:UserName", "نام کاربری"),
                    ("Field:EditionName", "نام")),
                new RequiredAttribute(),
                ValidationMessageTemplates.LocalizeDisplayName(
                    new MapLocalizer(("Field:UserName", "نام کاربری")),
                    "Field:UserName"));
            userName.ShouldBe("فیلد نام کاربری الزامی است.");
            userName.ShouldNotContain("Field:");
            userName.ShouldNotStartWith(".");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
            CultureInfo.CurrentUICulture = previousUi;
        }
    }

    [Fact]
    public void Compare_MinLength_and_Email_use_the_Persian_template_and_a_localized_name()
    {
        var localizer = new MapLocalizer(
            ("'{0}' and '{1}' do not match.", "'{0}' و '{1}' مطابقت ندارند."),
            ("The field {0} must be a string or array type with a minimum length of '{1}'.", "فیلد {0} باید حداقل '{1}' نویسه باشد."),
            ("The {0} field is not a valid e-mail address.", "فیلد {0} یک نشانی ایمیل معتبر نیست."),
            ("Field:NewPassword", "رمز عبور جدید"),
            ("Field:TargetEmailAddress", "نشانی ایمیل گیرنده"));

        var compare = ValidationMessageTemplates.Format(
            localizer,
            new CompareAttribute("NewPassword"),
            ValidationMessageTemplates.LocalizeDisplayName(localizer, "Field:NewPassword"));
        compare.ShouldContain("مطابقت ندارند");
        compare.ShouldContain("رمز عبور جدید");

        var minLength = ValidationMessageTemplates.Format(
            localizer,
            new MinLengthAttribute(6),
            "رمز عبور جدید");
        minLength.ShouldContain("حداقل");
        minLength.ShouldContain("6");

        var email = ValidationMessageTemplates.Format(
            localizer,
            new EmailAddressAttribute(),
            ValidationMessageTemplates.LocalizeDisplayName(localizer, "Field:TargetEmailAddress"));
        email.ShouldBe("فیلد نشانی ایمیل گیرنده یک نشانی ایمیل معتبر نیست.");
        email.ShouldNotContain("is not a valid e-mail address");
        email.ShouldNotContain("TargetEmailAddress");
    }

    [Fact]
    public void Role_create_submits_through_the_form()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "identity",
                "src",
                "SufiChain.SufiPlatform.Identity.Blazor",
                "Components",
                "RoleCreateModal.razor");
            if (File.Exists(candidate))
            {
                var markup = File.ReadAllText(candidate);
                markup.ShouldContain("id=\"role-create-form\"");
                markup.ShouldContain("form=\"role-create-form\"");
                markup.ShouldContain("Type=\"submit\"");
                markup.ShouldNotContain("OnClick=\"OnValidSubmitAsync\"");
                return;
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("RoleCreateModal.razor was not found from the test output directory.");
    }

    [Fact]
    public void TenantCreateDto_Required_UsesLocalizedLabel_Fa()
    {
        ReadValidation("fa.json").ShouldContain("\"Field:AdminEmailAddress\": \"آدرس ایمیل مدیر\"");
        var localizer = new MapLocalizer(
            ("The {0} field is required.", "فیلد {0} الزامی است."),
            ("Field:AdminEmailAddress", "آدرس ایمیل مدیر"),
            ("Field:AdminPassword", "رمز عبور مدیر"),
            ("Field:TenantName", "نام مستاجر"));
        var message = ValidationMessageTemplates.Format(
            localizer,
            new RequiredAttribute(),
            ValidationMessageTemplates.LocalizeDisplayName(localizer, "Field:AdminEmailAddress"));
        message.ShouldBe("فیلد آدرس ایمیل مدیر الزامی است.");
        message.ShouldNotContain("AdminEmailAddress");
    }

    [Fact]
    public void TenantCreateDto_Required_UsesLocalizedLabel_En()
    {
        ReadValidation("en.json").ShouldContain("\"Field:TenantName\": \"Tenant Name\"");
        ReadValidation("en.json").ShouldContain("\"Field:AdminPassword\": \"Admin Password\"");
        var source = ReadRepoFile(
            "modules", "tenants", "src",
            "SufiChain.SufiPlatform.Tenants.Application.Contracts",
            "TenantCreateDto.cs");
        source.ShouldContain("[Display(Name = \"Field:AdminEmailAddress\")]");
        source.ShouldContain("[Display(Name = \"Field:AdminPassword\")]");
        ReadRepoFile(
            "modules", "tenants", "src",
            "SufiChain.SufiPlatform.Tenants.Application.Contracts",
            "TenantCreateOrUpdateDtoBase.cs").ShouldContain("[Display(Name = \"Field:TenantName\")]");
    }

    [Fact]
    public void TenantCreate_EmptySubmit_NoRawPropertyNames()
    {
        var localizer = new MapLocalizer(
            ("The {0} field is required.", "The {0} field is required."),
            ("Field:AdminEmailAddress", "Admin Email Address"),
            ("Field:AdminPassword", "Admin Password"),
            ("Field:TenantName", "Tenant Name"));
        foreach (var key in new[] { "Field:TenantName", "Field:AdminEmailAddress", "Field:AdminPassword" })
        {
            var message = ValidationMessageTemplates.Format(
                localizer,
                new RequiredAttribute(),
                ValidationMessageTemplates.LocalizeDisplayName(localizer, key));
            message.ShouldNotContain("AdminEmailAddress");
            message.ShouldNotContain("AdminPassword");
            message.ShouldNotContain("Field:");
        }
    }

    [Theory]
    [InlineData("en", "Email", "The {0} field is not a valid e-mail address.", "The Email field is not a valid e-mail address.")]
    [InlineData("fa", "ایمیل", "فیلد {0} یک آدرس ایمیل معتبر نیست.", "فیلد ایمیل یک آدرس ایمیل معتبر نیست.")]
    [InlineData("ar", "البريد الإلكتروني", "الحقل {0} لا يمثل عنوان بريد إلكتروني صالح.", "الحقل البريد الإلكتروني لا يمثل عنوان بريد إلكتروني صالح.")]
    [InlineData("es", "Correo electrónico", "El campo {0} no es una dirección de e-mail valida.", "El campo Correo electrónico no es una dirección de e-mail valida.")]
    public void PlusAlias_IsAccepted_AndInvalidEmail_IsLocalized(string culture, string label, string template, string expected)
    {
        var json = ReadValidation(culture + ".json");
        json.ShouldContain("\"Field:Email\": \"" + label + "\"");
        json.ShouldContain("\"" + SufiEmailAddressAttribute.MessageKey + "\": \"" + template + "\"");
        var probe = new ValidationContext(new EmailField()) { MemberName = nameof(EmailField.Email) };
        new SufiEmailAddressAttribute().GetValidationResult("name+tag@gmail.com", probe).ShouldBe(ValidationResult.Success);
        new SufiEmailAddressAttribute().GetValidationResult("a+b+c@example.co.uk", probe).ShouldBe(ValidationResult.Success);
        new SufiEmailAddressAttribute().GetValidationResult("not-an-email", probe).ShouldNotBe(ValidationResult.Success);

        var localizer = new ResourceLocalizer(new MapLocalizer(
            (SufiEmailAddressAttribute.MessageKey, template),
            ("Field:Email", label)));
        var model = new EmailField { Email = "name+tag@gmail.com" };
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            model,
            new ValidationContext(model, new SingleServiceProvider(localizer), null),
            results,
            validateAllProperties: true).ShouldBeTrue();

        model.Email = "not-an-email";
        results.Clear();
        Validator.TryValidateObject(
            model,
            new ValidationContext(model, new SingleServiceProvider(localizer), null),
            results,
            validateAllProperties: true).ShouldBeFalse();
        results.ShouldContain(result => result.ErrorMessage == expected);
        results.ShouldNotContain(result => result.ErrorMessage != null && result.ErrorMessage.Contains("Field:"));

        var server = new LocalizedAttributeValidationResultProvider(localizer).GetOrDefault(
            new EmailAddressAttribute(),
            "not-an-email",
            new ValidationContext(model) { MemberName = nameof(EmailField.Email), DisplayName = "Field:Email" });
        server.ShouldNotBeNull();
        server!.ErrorMessage.ShouldBe(expected);
        server.ErrorMessage.ShouldNotContain("Field:");
    }

    private sealed class EmailField
    {
        [SufiEmailAddress]
        [Display(Name = "Field:Email")]
        public string Email { get; set; } = string.Empty;
    }

    private sealed class ResourceLocalizer : IStringLocalizer<SufiValidationResource>
    {
        private readonly IStringLocalizer _inner;

        public ResourceLocalizer(IStringLocalizer inner) => _inner = inner;

        public LocalizedString this[string name] => _inner[name];

        public LocalizedString this[string name, params object[] arguments] => _inner[name, arguments];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            _inner.GetAllStrings(includeParentCultures);
    }

    private sealed class SingleServiceProvider : IServiceProvider
    {
        private readonly object _service;

        public SingleServiceProvider(object service) => _service = service;

        public object? GetService(Type serviceType) =>
            serviceType.IsInstanceOfType(_service) ? _service : null;
    }

    private static string ReadValidation(string fileName) =>
        ReadRepoFile("framework", "SufiChain.SufiPlatform.Validation", "Localization", "SufiValidation", fileName);

    private static string ReadRepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(new[] { dir.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException(string.Join('/', parts));
    }

    [Fact]
    public void Unknown_display_name_stays_the_raw_property_name()
    {
        var localizer = new MapLocalizer(("The {0} field is required.", "فیلد {0} الزامی است."));
        ValidationMessageTemplates.LocalizeDisplayName(localizer, "AdminPassword").ShouldBe("AdminPassword");
    }

    [Fact]
    public void Finance_fa_labels_cash_flow_and_fx_gain_loss()
    {
        var fa = ReadFinanceFa();
        fa.ShouldContain("\"Accounting:CashFlow\": \"جریان نقدی\"");
        fa.ShouldContain("\"Accounting:FxGainLoss\": \"سود و زیان ارز\"");
    }

    private static string ReadFinanceFa()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(
                dir.FullName,
                "modules",
                "finance",
                "src",
                "SufiChain.SufiPlatform.SufiFinance.Domain.Shared",
                "Localization",
                "SufiFinance",
                "fa.json");
            if (File.Exists(candidate))
            {
                return File.ReadAllText(candidate);
            }

            dir = dir.Parent;
        }

        throw new FileNotFoundException("SufiFinance fa.json was not found from the test output directory.");
    }

    private sealed class MapLocalizer : IStringLocalizer
    {
        private readonly Dictionary<string, string> _map;

        public MapLocalizer(params (string Key, string Value)[] entries)
        {
            _map = entries.ToDictionary(entry => entry.Key, entry => entry.Value);
        }

        public LocalizedString this[string name]
        {
            get
            {
                var found = _map.TryGetValue(name, out var value);
                return new LocalizedString(name, found ? value! : name, resourceNotFound: !found);
            }
        }

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            _map.Select(pair => new LocalizedString(pair.Key, pair.Value, false));
    }
}
