using Spectre.Console;
using Spectre.Console.Cli;

namespace SufiChain.SufiPlatform.CLI.Commands;

/// <summary>
/// Command to show help information.
/// </summary>
public class HelpCommand : Command<HelpCommand.Settings>
{
    public class Settings : CommandSettings
    {
    }

    public override int Execute(CommandContext context, Settings settings)
    {
        AnsiConsole.Write(new FigletText("Sufi CLI").Color(Color.Blue));
        AnsiConsole.WriteLine();
        
        AnsiConsole.MarkupLine("[bold]SufiChain Sufi Platform CLI[/]");
        AnsiConsole.MarkupLine("Scaffolds new Sufi Platform solutions with customizable options.");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[bold yellow]Commands:[/]");
        AnsiConsole.MarkupLine("  [green]new[/] <name>    Creates a new Sufi Platform solution");
        AnsiConsole.MarkupLine("  [green]help[/]         Shows this help information");
        AnsiConsole.MarkupLine("  [green]login[/]        Signs in to the Sufi console");
        AnsiConsole.MarkupLine("  [green]logout[/]       Clears the stored console credential");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[bold yellow]Options for 'new' command:[/]");
        var table = new Table();
        table.AddColumn("Option");
        table.AddColumn("Description");
        table.AddColumn("Default");
        table.Border = TableBorder.Simple;

        table.AddRow("-d, --database", "Database provider: 'ef' or 'mongo'", "mongo");
        table.AddRow("--tiered", "Tiered architecture with separate API + Auth hosts", "false");
        table.AddRow("--solution-kind", "Solution type: webapp or layered", "layered");
        table.AddRow("--modules", "Additional module keys to include", "none");
        table.AddRow("--exclude-modules", "Remove modules from the default full profile", "none");
        table.AddRow("--no-default-modules", "Generate the platform foundation only", "false");
        table.AddRow("--include-website", "Include optional Blazor.WebSite host (tiered only)", "false");
        table.AddRow("-o, --output", "Output directory", "current directory");
        table.AddRow("--license", "Licence to request: free or paid", "free");

        AnsiConsole.Write(table);
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[bold yellow]Examples:[/]");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject -d ef");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject -d mongo --solution-kind webapp");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject -d ef --tiered -o C:\\Projects");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject --exclude-modules finance,helpdesk");
        AnsiConsole.MarkupLine("  sufi new MyCompany.MyProject --no-default-modules --modules cms,forms");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[bold yellow]Database Providers:[/]");
        AnsiConsole.MarkupLine("  [green]mongo[/] (MongoDB)     - NoSQL document database (default)");
        AnsiConsole.MarkupLine("  [green]ef[/] (EF Core)        - Entity Framework Core with SQL Server");
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine("[bold yellow]Architectures:[/]");
        AnsiConsole.MarkupLine("  [green]Layered[/] (default)   - Blazor.WebApp + HttpApi.Host");
        AnsiConsole.MarkupLine("  [green]Tiered[/]              - Blazor.WebApp + HttpApi.Host + AuthServer");
        AnsiConsole.MarkupLine("  [green]WebApp[/]              - Integrated Blazor.WebApp with embedded API and cookie auth");
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine("[bold yellow]Modules:[/]");
        AnsiConsole.MarkupLine("  The default full profile installs every production feature pack.");
        AnsiConsole.MarkupLine("  Reduce it with [green]--exclude-modules[/], or start minimal with [green]--no-default-modules[/].");

        return 0;
    }
}
