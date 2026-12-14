# SufiCRM API

## Application service contracts

- `IActivityAppService`
- `ICompanyAppService`
- `IContactAppService`
- `IContactCompanyLinkAppService`
- `IContactInvitationSettingsAppService`
- `IContactOnboardingBridgeAppService`
- `IContactOnboardingOtpAppService`
- `IDealAppService`
- `IPipelineAppService`

## HTTP controllers

- `ContactController`
- `ContactOnboardingOtpController`

HttpApi projects, when listed in [Architecture](architecture.md), expose the application services through the standard ABP dynamic API and any controller in this list.