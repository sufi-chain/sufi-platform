using SufiChain.SufiPlatform.Data;

using SufiChain.SufiPlatform.Localization;



namespace SufiChain.SufiPlatform.SufiAI.Hooshvare.Hooshvare;



public static class PlatformHooshvareLocalizationSeeder

{

    public static async Task SeedAsync(

        ILocalizationTextSeeder seeder,

        string resourceName,

        string hooshvareKey,

        HooshvareSeedTexts texts,

        Guid? tenantId = null,

        bool overwriteTenantOwnedTexts = false,

        CancellationToken cancellationToken = default)

    {

        ArgumentNullException.ThrowIfNull(seeder);

        ArgumentException.ThrowIfNullOrWhiteSpace(resourceName);

        ArgumentException.ThrowIfNullOrWhiteSpace(hooshvareKey);

        ArgumentNullException.ThrowIfNull(texts);



        // Platform seed texts are code-owned. Host display names and shortcuts refresh on seed.
        // Tenant display names and shortcuts stay administrator-owned once created.
        // System prompts are English for every culture and overwrite host and tenant rows.
        var overwriteExisting = overwriteTenantOwnedTexts || tenantId == null;


        await seeder.UpsertAsync(

            resourceName,

            BusinessLocalizationKeys.HooshvareDisplayName(hooshvareKey),

            texts.DisplayName,

            tenantId,

            overwriteExisting,

            cancellationToken);



        await seeder.UpsertAsync(

            resourceName,

            BusinessLocalizationKeys.HooshvareSystemPrompt(hooshvareKey),

            texts.SystemPrompt,

            tenantId,

            overwriteExisting: true,

            cancellationToken);



        foreach (var (shortcutId, cultureValues) in texts.Shortcuts)

        {

            if (cultureValues.Count == 0)

            {

                continue;

            }



            await seeder.UpsertAsync(

                resourceName,

                BusinessLocalizationKeys.HooshvareShortcut(hooshvareKey, shortcutId),

                cultureValues,

                tenantId,

                overwriteExisting,

                cancellationToken);

        }

    }

}

