using Spectre.Console;

namespace EceyEV.Helpers
{
    public static class UIHelper
    {
        public static void Header(string title)
        {
            AnsiConsole.Clear();
            AnsiConsole.Write(new FigletText("E-Cey EV").Color(Color.DeepSkyBlue1));
            AnsiConsole.Write(new Rule($"[bold deepskyblue1]{title}[/]").RuleStyle("deepskyblue1"));
            AnsiConsole.WriteLine();
        }

        public static void Success(string msg) =>
            AnsiConsole.MarkupLine($"[bold green]✔ {msg}[/]");

        public static void Error(string msg) =>
            AnsiConsole.MarkupLine($"[bold red]✘ {msg}[/]");

        public static void Info(string msg) =>
            AnsiConsole.MarkupLine($"[bold yellow]ℹ {msg}[/]");

        public static void PressAnyKey()
        {
            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[grey]Press any key to continue...[/]");
            Console.ReadKey(true);
        }

        public static bool Confirm(string question) =>
            AnsiConsole.Confirm(question);

        public static string Ask(string prompt, string? defaultValue = null)
        {
            if (defaultValue != null)
                return AnsiConsole.Ask<string>($"[cyan]{prompt}[/]", defaultValue);
            return AnsiConsole.Ask<string>($"[cyan]{prompt}[/]");
        }

        public static string AskOptional(string prompt)
        {
            AnsiConsole.Markup($"[cyan]{prompt} (optional, press Enter to skip):[/] ");
            return Console.ReadLine() ?? "";
        }

        public static T Select<T>(string prompt, IEnumerable<T> choices) where T : notnull =>
            AnsiConsole.Prompt(new SelectionPrompt<T>().Title($"[cyan]{prompt}[/]").AddChoices(choices).PageSize(10));

        public static string SelectString(string prompt, IEnumerable<string> choices) =>
            AnsiConsole.Prompt(new SelectionPrompt<string>().Title($"[cyan]{prompt}[/]").AddChoices(choices).PageSize(10));

        public static int AskInt(string prompt, int min = 0, int max = int.MaxValue)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<int>($"[cyan]{prompt}[/]")
                    .Validate(v => v >= min && v <= max
                        ? ValidationResult.Success()
                        : ValidationResult.Error($"[red]Value must be between {min} and {max}[/]")));
        }

        public static decimal AskDecimal(string prompt, decimal min = 0)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<decimal>($"[cyan]{prompt}[/]")
                    .Validate(v => v >= min
                        ? ValidationResult.Success()
                        : ValidationResult.Error($"[red]Value must be >= {min}[/]")));
        }

        public static DateTime AskDate(string prompt)
        {
            return AnsiConsole.Prompt(
                new TextPrompt<DateTime>($"[cyan]{prompt} (yyyy-MM-dd):[/]")
                    .Validate(d => d != default
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]Invalid date[/]")));
        }

        public static Table MakeTable(params string[] headers)
        {
            var t = new Table().Border(TableBorder.Rounded).BorderColor(Color.DeepSkyBlue1);
            foreach (var h in headers)
                t.AddColumn(new TableColumn($"[bold deepskyblue1]{h}[/]"));
            return t;
        }

        public static void ShowError(Exception ex)
        {
            AnsiConsole.WriteLine();
            AnsiConsole.WriteException(ex, ExceptionFormats.ShortenEverything);
        }
    }
}
