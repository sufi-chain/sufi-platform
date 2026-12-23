# CLI Tool

The `sufi` CLI is the starting point for vertical solution teams using Sufi. Its main job is to generate a solution from the platform templates so the team can start building a product without assembling the baseline architecture by hand.

If your team is consuming the platform rather than contributing to `sufi-platform/`, this is the command surface you care about first.

## Install

### From NuGet.org (Recommended)

The Sufi CLI is published to NuGet.org as a .NET global tool:

```bash
dotnet tool install --global SufiChain.SufiPlatform.CLI
sufi --version
```

Install the tool from nuget.org.

### Update the CLI

To update to the latest version:

```bash
dotnet tool update --global SufiChain.SufiPlatform.CLI
```

### Uninstall

To remove the CLI:

```bash
dotnet tool uninstall --global SufiChain.SufiPlatform.CLI
```

## Main commands

| Command | Purpose |
| --- | --- |
| `sufi new` | Start interactive solution generation. Does not ask for a login or a licence |
| `sufi new <Name>` | Generate a solution non-interactively |
| `sufi new --list-modules` | List every module in the CLI registry |
| `sufi list` | List available templates |
| `sufi help` | Show command help in English, Persian, Arabic, or Spanish |
| `sufi version` or `sufi --version` | Show CLI version |


## `new` command options

| Option | Purpose | Notes |
| --- | --- | --- |
| `-d`, `--database` | Choose `ef` or `mongo` | Defaults to `mongo` |
| `--solution-kind` | `webapp` or `layered` | Default is `layered`. `webapp` is one Blazor host |
| `--tiered` | Separate HttpApi and AuthServer hosts | Use with `layered` |
| `--include-website` | Add the Blazor.WebSite host | Tiered solutions |
| `--multi-tenancy` | Accepted and ignored | Generated hosts stay one organization |
| `--ef-provider` | `sqlserver`, `postgresql`, `mysql`, `mariadb`, or `sqlite` | Used when `--database ef` |
| `--connection-string` | Initial database connection string | Optional |
| `--modules` | Extra module keys | Foundation keys stay included and cannot be excluded |
| `--exclude-modules` | Module keys to leave out | Comma-separated |
| `--no-default-modules` | Foundation modules only | |
| `-o`, `--output` | Output directory | Default is the current directory |
| `--list-modules` | Print module keys and exit | |
| `--no-interactive` | Skip the wizard | Requires a solution name |


## Typical generation examples

Interactive wizard:

```bash
sufi new
```

Layered EF Core solution with PostgreSQL and a tiered host. The generated app stays single-organization:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider postgresql \
  --solution-kind layered \
  --tiered
```

One Blazor host on MongoDB:

```bash
sufi new MyCompany.MyProduct \
  --database mongo \
  --solution-kind webapp \
  --no-interactive
```

Layered EF Core solution with PostgreSQL, a separate API host, and Finance excluded:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider postgresql \
  --solution-kind layered \
  --tiered \
  --exclude-modules finance \
  --no-interactive
```

WebApp on MySQL, written to another folder:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider mysql \
  --solution-kind webapp \
  --output ./my-projects \
  --no-interactive
```


## What the CLI generates

Depending on the options you choose, the generated solution will typically include:

- standard Sufi Platform and ABP layering
- the selected host style, `webapp` or `layered`
- the selected database setup
- the baseline platform modules
- optional modules requested through the CLI

A tiered layered solution has separate AuthServer, HttpApi.Host, and Blazor.WebApp projects. A `webapp` solution runs from Blazor.WebApp.


## After generation

Your next steps are usually:

1. start the database and Redis locally, often with Docker
2. update connection strings if needed
3. run `dotnet restore`
4. run `dotnet build`
5. run `DbMigrator` when the solution uses EF Core
6. run the generated host projects with `dotnet run`

The full end-to-end path is described in [Getting Started](../getting-started.md).


## Available Templates

The CLI includes templates for different solution architectures and database providers:

| Template | Solution Kind | Database | Description |
|----------|---------------|----------|-------------|
| WebApp + MongoDB | WebApp | MongoDB | All-in-one Blazor host with MongoDB |
| WebApp + EF Core | WebApp | EF Core | All-in-one Blazor host with SQL database |
| Layered + MongoDB | Layered | MongoDB | Separated layers with MongoDB |
| Layered + EF Core | Layered | EF Core | Separated layers with SQL database |

When you choose EF Core, you can select from these providers:
- PostgreSQL (recommended)
- SQL Server
- MySQL
- MariaDB
- SQLite


## Packages and images

`sufi new` does not ask you to sign in, does not call a SaaS licence API, and does not write a licensing section into `appsettings.json`.

The CLI registry includes foundation modules that cannot be excluded, default optional modules, and `file-manager-demo`. Published catalog modules are `ai-hooshvare`, `branding`, `cms`, `com`, `crm`, `dashboard`, `finance`, `forms`, and `helpdesk`. `editions` is also a default optional module. `InstallPublishedModulesStep` adds the selected packages from nuget.org. Run `sufi new --list-modules` for the full key list.

Generated solutions restore packages from nuget.org. The optional `cms-public` image is `sufichain/cms-public` on Docker Hub.

Files written by `sufi new` from `templates/app` are under the MIT License. The Sufi Platform framework and modules remain AGPL-3.0-only.

## Troubleshooting

### CLI not found after install

Add .NET tools to your PATH:

```bash
# Linux/Mac
export PATH="$PATH:$HOME/.dotnet/tools"

# Windows PowerShell
$env:PATH += ";$HOME\.dotnet\tools"
```
