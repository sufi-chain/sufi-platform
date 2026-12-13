namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



internal static class HooshvarePlaygroundContextFieldMapper

{

    public static List<HooshvarePlaygroundContextFieldDto> Project(

        string? hooshvareKey,

        IReadOnlyList<string> requiredContextKeys)

    {

        var fields = PlatformHooshvareContextFields.GetFields(hooshvareKey);

        if (fields.Count > 0)

        {

            return fields.Select(Map).ToList();

        }



        return requiredContextKeys

            .Where(key => !string.IsNullOrWhiteSpace(key))

            .Select(key => new HooshvarePlaygroundContextFieldDto

            {

                Key = key.Trim(),

                ValueKind = HooshvareContextFieldKind.Text,

                Required = true

            })

            .ToList();

    }



    private static HooshvarePlaygroundContextFieldDto Map(HooshvareContextFieldDescriptor field) =>

        new()

        {

            Key = field.Key,

            ValueKind = field.ValueKind,

            Required = field.Required,

            DependsOn = field.DependsOn,

            Source = field.Source,

            MaxLength = field.MaxLength,

            AllowedValues = field.AllowedValues?.ToList() ?? []

        };

}

