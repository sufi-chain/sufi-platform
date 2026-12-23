# Setting Management Configuration

The settings page is `/panel/admin/settings` and requires `SufiSettings.Settings`.

Email editing also requires `SufiSettings.Emailing`. Sending a test email requires `SufiSettings.Emailing.Test`. Time zone editing requires `SufiSettings.TimeZone`.

Register a new group by implementing `ISettingComponentContributor` and adding it to `SettingManagementComponentOptions`.
