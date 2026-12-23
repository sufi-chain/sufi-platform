# Contributing to Sufi Platform

Thank you for contributing to Sufi Platform.

## Before you start

- Read the [README](README.md) for the repository layout, modules, and how to create an application.
- Use the `dev` branch as the default branch for day-to-day work.
- Keep `main` as the integration branch. Open feature and fix pull requests against `dev`.

## Development setup

1. Install the .NET 10 SDK.
2. Clone this repository.
3. Restore and build from the repository root with the .NET CLI.

```bash
dotnet restore SufiChain.SufiPlatform.slnx
dotnet build SufiChain.SufiPlatform.slnx -c Release
dotnet test SufiChain.SufiPlatform.slnx -c Release
```

Public restore uses SufiBlazor from nuget.org at `SufiBlazorVersion`. A workspace checkout may still use local project references.

Package versions live in `versions.props`. `SufiVersion` is the platform and SufiTheme pin. A nuget.org publish uses the tag `nuget-v<SufiVersion>` from this repository.

GitHub Actions on `dev`, `main`, and pull requests restore, build, test, and pack on GitHub-hosted runners.

Docker is useful when you want PostgreSQL, SQL Server, MySQL, MariaDB, or MongoDB in a container. SQLite needs no extra server.

## Making a change

1. Create a branch from `dev`.
2. Keep the change focused. Match the existing module layout, naming, and localization files.
3. Add or update tests that cover the behavior you changed.
4. Localize user-facing strings for `fa`, `en`, `ar`, and `es`.
5. Do not commit secrets, private keys, credentials, tokens, certificates, `.env` files, or runtime state.

## Pull requests

- Target `dev` unless a maintainer asks for another branch.
- Describe why the change exists and how you verified it.
- Keep package versions in `versions.props`. Do not hard-code versions in project files.
- Do not add EF Core migrations unless a maintainer asked for migration work.

## Reporting issues

Include the Sufi Platform version, the host or module, steps to reproduce, and the expected and actual result.

## License

By contributing, you agree that your contribution is licensed under the same license as this repository. See [LICENSE](LICENSE).
