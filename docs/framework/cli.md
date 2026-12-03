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

beta.12 installs the tool from nuget.org only. The private feed `nuget.sufichain.com` is not part of this version.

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
| `sufi login` | Sign in to the console and store a private credential |
| `sufi logout` | Delete the stored credential |
| `sufi new` | Start interactive solution generation. Requires `sufi login` |
| `sufi new <Name>` | Generate a solution non-interactively. Requires `sufi login` |
| `sufi new --list-modules` | List modules. Does not require login |
| `sufi list` | List available templates |
| `sufi help` | Show command help |
| `sufi version` or `sufi --version` | Show CLI version |


## `new` command options

| Option | Purpose | Notes |
| --- | --- | --- |
| `-d`, `--database` | Choose `ef` or `mongo` | Defaults to `mongo` |
| `--solution-kind` | Choose `single` or `layered` | Defaults to `layered` |
| `--tiered` | Split auth and API hosts in layered solutions | Valid for layered only |
| `--multi-tenancy` | Enable multi-tenancy | Pulls tenant-aware setup into the solution |
| `--ef-provider` | Choose the EF provider | `sqlserver`, `postgresql`, `mysql`, `mariadb`, or `sqlite` |
| `--connection-string` | Provide the initial database connection string | Optional |
| `--modules` | Add optional modules | Core modules are still included |
| `-o`, `--output` | Choose the output directory | Defaults to the current directory |
| `--list-modules` | Show available modules and exit | Does not require `sufi login` |
| `--license` | `free` or `paid` | Default `free`. Requests a licence while creating the host |
| `--no-interactive` | Force non-interactive mode | Requires a solution name |


## Typical generation examples

Interactive wizard:

```bash
sufi new
```

Layered EF Core solution with PostgreSQL, tiered architecture, and multi-tenancy:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider postgresql \
  --solution-kind layered \
  --tiered \
  --multi-tenancy
```

Single-host MongoDB solution:

```bash
sufi new MyCompany.MyProduct \
  --database mongo \
  --solution-kind single
```

Layered EF Core solution with SQL Server and all modules:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider sqlserver \
  --solution-kind layered \
  --multi-tenancy \
  --modules file-manager,audit-logging,background-jobs,localization-management,short-link-generator
```

Single-host EF Core solution with MySQL:

```bash
sufi new MyCompany.MyProduct \
  --database ef \
  --ef-provider mysql \
  --solution-kind single \
  --output ./my-projects
```


## What the CLI generates

Depending on the options you choose, the generated solution will typically include:

- standard Sufi Platform and ABP layering
- the selected host style, such as single or layered
- the selected database setup
- the baseline platform modules
- optional modules requested through the CLI

For tiered layered solutions, expect separate auth, API, and UI hosts. For single-host solutions, expect a simpler run path centered around one main host.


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
| Single + MongoDB | Single | MongoDB | All-in-one Blazor host with MongoDB |
| Single + EF Core | Single | EF Core | All-in-one Blazor host with SQL database |
| Layered + MongoDB | Layered | MongoDB | Separated layers with MongoDB |
| Layered + EF Core | Layered | EF Core | Separated layers with SQL database |

When you choose EF Core, you can select from these providers:
- PostgreSQL (recommended)
- SQL Server
- MySQL
- MariaDB
- SQLite


## beta.12 licence and feeds

`sufi login` stores the console credential at `~/.sufi/cli-credential.json`. On Unix the file mode is `0600` and the directory mode is `0700`. The public client id is `SufiPlatform_CLI`. The default authority is `https://console.sufichain.com`.

`sufi new` asks the console for a licence before it writes the solution. A free key is written to `data/ce-license.json`, and `SufiLicensing` is added to `appsettings.json`, so the first run is licensed. A paid request is written to `data/license-request.json` and no token is written. Setup is not complete until a valid key exists. Without a stored login the command prints `run `sufi login` first`.

Limits come from the SaaS plan. An empty user limit, storage limit, or expiry means unlimited. The free plan is seeded with 100 users, 100 GiB, and no expiry. Renew signs a new file from the plan's current limits.

An offline licence is a signed file. Download it from the licence-keys page, or from **Licence** on a host that already has an offline file (`/panel/admin/licensing`). On a self-hosted install, import that file on the same page. The host checks the signature, the claims, and the offline flag. A changed file or an expired file is refused. An offline file does not need the daily confirm. See [Licensing](licensing.md).

Generated solutions restore packages from nuget.org. The optional `cms-public` image is `sufichain/cms-public` on Docker Hub. Publishing that image, and publishing `SufiChain.SufiPlatform.Licensing.Runtime` to nuget.org, is a DevOps follow-up. The package packs at `0.1.0-alpha.2.0.0`.

## Troubleshooting

### CLI not found after install

Add .NET tools to your PATH:

```bash
# Linux/Mac
export PATH="$PATH:$HOME/.dotnet/tools"

# Windows PowerShell
$env:PATH += ";$HOME\.dotnet\tools"
```
