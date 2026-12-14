using System.ComponentModel.DataAnnotations;
using System.Text;
using Shouldly;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Contacts;
using SufiChain.SufiPlatform.SufiCRM.Contacts.Localization;
using Volo.Abp.Validation;
using Xunit;

namespace SufiChain.SufiPlatform.SufiCRM.Contacts;

public class ContactImportAndNameTests
{
    [Fact]
    public void Whitespace_display_name_is_trimmed_and_rejected()
    {
        var blank = new CreateUpdateContactDto { DisplayName = "   ", FirstName = "  Ada  ", Email = "  ada@example.com  " };
        ContactInput.TryNormalize(blank).ShouldBeFalse();
        blank.DisplayName.ShouldBe(string.Empty);
        blank.FirstName.ShouldBe("Ada");
        blank.Email.ShouldBe("ada@example.com");

        var named = new CreateUpdateContactDto { DisplayName = "  Ada Lovelace  " };
        ContactInput.TryNormalize(named).ShouldBeTrue();
        named.DisplayName.ShouldBe("Ada Lovelace");
    }

    [Theory]
    [InlineData("not-an-email", "+989121234567")]
    [InlineData("ada@example.com", "er")]
    public void Save_rejects_a_bad_email_or_phone(string email, string phone)
    {
        var input = new CreateUpdateContactDto
        {
            DisplayName = "Ada",
            Email = email,
            PhoneNumber = phone
        };
        ContactInput.TryNormalize(input);

        Should.Throw<AbpValidationException>(() =>
            ContactAppService.EnsureContactChannels(input, "bad email", "bad phone"));
    }

    [Fact]
    public void Save_accepts_a_real_email_and_phone()
    {
        var input = new CreateUpdateContactDto
        {
            DisplayName = "Ada",
            Email = "ada@example.com",
            PhoneNumber = "+989121234567"
        };
        ContactInput.TryNormalize(input);

        ContactAppService.EnsureContactChannels(input, "bad email", "bad phone");
    }

    [Theory]
    [InlineData("en", "Display name is required.")]
    [InlineData("fa", "نام نمایشی الزامی است.")]
    [InlineData("ar", "الاسم المعروض مطلوب.")]
    [InlineData("es", "El nombre para mostrar es obligatorio.")]
    public void Server_rejects_a_whitespace_name_with_the_localized_validation_error(string culture, string message)
    {
        Localization(culture).ShouldContain("\"DisplayNameRequired\": \"" + message + "\"");
        var input = new CreateUpdateContactDto { DisplayName = " \t " };

        var exception = Should.Throw<AbpValidationException>(() =>
            ContactAppService.EnsureDisplayName(input, message));

        exception.ValidationErrors.Count.ShouldBe(1);
        exception.ValidationErrors[0].ErrorMessage.ShouldBe(message);
        exception.ValidationErrors[0].MemberNames.ShouldContain(nameof(CreateUpdateContactDto.DisplayName));
        input.DisplayName.ShouldBe(string.Empty);
    }

    [Fact]
    public void Domain_stores_the_trimmed_display_name()
    {
        var contact = new Contact(Guid.NewGuid(), null, "  Ada  ", "  Ada  ", "  Lovelace  ", "  ada@example.com  ", "  +98912  ");

        contact.DisplayName.ShouldBe("Ada");
        contact.FirstName.ShouldBe("Ada");
        contact.Surname.ShouldBe("Lovelace");
        contact.Email.ShouldBe("ada@example.com");
        contact.PhoneNumber.ShouldBe("+98912");
        Should.Throw<ArgumentException>(() => contact.SetNames("   ", null, null));
    }

    [Fact]
    public void Template_round_trip_keeps_the_bom_and_one_sample_row()
    {
        var template = ContactCsv.BuildTemplate(key => key);
        var bytes = Encoding.UTF8.GetBytes(template);

        ((int)bytes[0]).ShouldBe(0xEF);
        ((int)bytes[1]).ShouldBe(0xBB);
        ((int)bytes[2]).ShouldBe(0xBF);
        bytes.Length.ShouldBeLessThan(1024);

        var rows = ContactCsv.Parse(template);
        rows.Count.ShouldBe(1);
        rows[0].MissingDisplayName.ShouldBeFalse();
        rows[0].DisplayName.ShouldBe("Sample Contact");
        rows[0].Email.ShouldBe("sample@example.com");
        rows[0].PhoneNumber.ShouldBe("+989120000000");
        rows[0].Latitude.ShouldBe("35.6892");
        rows[0].LocationLabel.ShouldBe("Tehran");
        rows[0].LineNumber.ShouldBe(2);
    }

    [Theory]
    [InlineData("en", "Display name", "First name", "Surname", "Email", "Phone number", "Latitude", "Longitude", "Location label")]
    [InlineData("fa", "نام نمایشی", "نام", "نام خانوادگی", "ایمیل", "شماره موبایل", "عرض جغرافیایی", "طول جغرافیایی", "برچسب موقعیت")]
    [InlineData("ar", "الاسم المعروض", "الاسم الأول", "اسم العائلة", "البريد الإلكتروني", "رقم الهاتف", "خط العرض", "خط الطول", "تسمية الموقع")]
    [InlineData("es", "Nombre para mostrar", "Nombre", "Apellido", "Correo", "Teléfono", "Latitud", "Longitud", "Etiqueta de ubicación")]
    public void Localized_headers_round_trip_including_a_reordered_persian_style_file(
        string culture,
        string displayName,
        string firstName,
        string surname,
        string email,
        string phone,
        string latitude,
        string longitude,
        string location)
    {
        var json = Localization(culture);
        json.ShouldContain("\"DisplayName\": \"" + displayName + "\"");
        var labels = new Dictionary<string, string>
        {
            ["DisplayName"] = displayName,
            ["FirstName"] = firstName,
            ["Surname"] = surname,
            ["Email"] = email,
            ["PhoneNumber"] = phone,
            ["Latitude"] = latitude,
            ["Longitude"] = longitude,
            ["LocationLabel"] = location
        };

        var template = ContactCsv.BuildTemplate(key => labels[key]);
        template[0].ShouldBe('\uFEFF');
        var imported = ContactCsv.Parse(template);
        imported.Count.ShouldBe(1);
        imported[0].DisplayName.ShouldBe("Sample Contact");
        imported[0].Email.ShouldBe("sample@example.com");

        var reordered = "\uFEFF" + email + "," + displayName + "\n" + "neda@example.com,Neda\n";
        var row = ContactCsv.Parse(reordered).Single();
        row.DisplayName.ShouldBe("Neda");
        row.Email.ShouldBe("neda@example.com");
        row.LineNumber.ShouldBe(2);
    }

    [Fact]
    public void Missing_display_name_reports_the_file_line_and_a_blank_line_is_skipped()
    {
        var csv = "DisplayName,Email\nAda,ada@example.com\n\n,missing@example.com\n";
        var rows = ContactCsv.Parse(csv);

        rows.Count.ShouldBe(2);
        rows[0].DisplayName.ShouldBe("Ada");
        rows[1].MissingDisplayName.ShouldBeTrue();
        rows[1].LineNumber.ShouldBe(4);
    }

    [Fact]
    public void Semicolon_delimiter_and_quoted_commas_are_read()
    {
        var csv = "DisplayName;Email\n\"Ada, Smith\";ada@example.com\n";
        var row = ContactCsv.Parse(csv).Single();

        row.DisplayName.ShouldBe("Ada, Smith");
        row.Email.ShouldBe("ada@example.com");
    }

    [Theory]
    [InlineData("en", "The file is larger than {0}.")]
    [InlineData("fa", "حجم فایل از {0} بیشتر است.")]
    [InlineData("ar", "حجم الملف أكبر من {0}.")]
    [InlineData("es", "El archivo supera {0}.")]
    public void Oversized_csv_is_rejected_before_it_is_parsed(string culture, string message)
    {
        Localization(culture).ShouldContain("\"ContactImportFileTooLarge\": \"" + message + "\"");
        Localization(culture).ShouldContain("\"ContactImportRowMissingName\"");
        Localization(culture).ShouldContain("{0}");

        var oversized = new string('a', ContactsConsts.MaxImportFileBytes + 1);
        ContactCsv.ExceedsSize(oversized).ShouldBeTrue();
        ContactCsv.Parse(oversized).ShouldBeEmpty();
        ContactCsv.ExceedsSize(ContactCsv.BuildTemplate(key => key)).ShouldBeFalse();
    }

    private static string Localization(string culture)
    {
        var assembly = typeof(ContactsResource).Assembly;
        var name = assembly.GetManifestResourceNames()
            .Single(resource => resource.Contains("Localization.Contacts." + culture + ".json", StringComparison.Ordinal));
        using var stream = assembly.GetManifestResourceStream(name);
        using var reader = new StreamReader(stream!, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
