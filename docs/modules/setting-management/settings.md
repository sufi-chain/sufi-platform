# Setting Management Settings

This module administers settings. It does not declare its own dotted setting names.

## Groups in the settings UI

- Email settings (`SufiSettings.Emailing`)
- Time zone (`Abp.Timing.TimeZone`)
- Identity settings (`SufiSettings.Identity`)
- External authentication settings (`SufiSettings.ExternalAuth`)
- Default language (`Abp.Localization.DefaultLanguage`)

Other modules contribute additional groups through `ISettingComponentContributor`.
