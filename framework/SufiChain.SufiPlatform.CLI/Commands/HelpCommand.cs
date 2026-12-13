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
        AnsiConsole.WriteLine(CliHelpText.ForCurrentCulture());
        return 0;
    }
}
