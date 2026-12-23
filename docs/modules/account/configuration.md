# Account Configuration

Account uses the host authentication scheme. Cookie authentication is the default for a single-host solution. A tiered solution uses the AuthServer and OpenIddict packages.

Public account routes cover login, registration, password reset, and OTP when those features are enabled. Authenticated routes cover profile, password change, and two-factor setup.

Remote service configuration follows the generated host `appsettings.json`. See [Installation](installation.md).
