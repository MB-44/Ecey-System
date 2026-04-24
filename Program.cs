using EceyEV.Helpers;
using EceyEV.UI;
using Spectre.Console;

namespace EceyEV
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.Title = "E-Cey EV Manufacturing System";

            // ── Connection Setup ──────────────────────────────────────────
            AnsiConsole.Clear();
            AnsiConsole.Write(new FigletText("E-Cey EV").Color(Color.DeepSkyBlue1));
            AnsiConsole.Write(new Rule("[bold deepskyblue1]Manufacturing Database System[/]").RuleStyle("deepskyblue1"));
            AnsiConsole.WriteLine();

            string connStr = "";
            bool connected = false;

            while (!connected)
            {
                AnsiConsole.MarkupLine("[bold yellow]Database Connection Setup[/]");
                AnsiConsole.WriteLine();

                var connMode = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[cyan]Select connection mode:[/]")
                        .AddChoices(
                            "Windows Authentication (trusted connection)",
                            "SQL Server Authentication (username + password)",
                            "Enter full connection string manually"
                        ));

                if (connMode.StartsWith("Windows"))
                {
                    var server = AnsiConsole.Ask<string>("[cyan]Server name[/]", @"localhost\SQLEXPRESS");
                    var db = AnsiConsole.Ask<string>("[cyan]Database name[/]", "ECEY_EV_SYSTEM");
                    connStr = $"Server={server};Database={db};Trusted_Connection=True;TrustServerCertificate=True;";
                }
                else if (connMode.StartsWith("SQL Server"))
                {
                    var server = AnsiConsole.Ask<string>("[cyan]Server name[/]", @"localhost\SQLEXPRESS");
                    var db = AnsiConsole.Ask<string>("[cyan]Database name[/]", "ECEY_EV_SYSTEM");
                    var user = AnsiConsole.Ask<string>("[cyan]Username[/]", "sa");
                    var pass = AnsiConsole.Prompt(new TextPrompt<string>("[cyan]Password:[/]").Secret());
                    connStr = $"Server={server};Database={db};User Id={user};Password={pass};TrustServerCertificate=True;";
                }
                else
                {
                    connStr = AnsiConsole.Ask<string>("[cyan]Enter full connection string:[/]");
                }

                AnsiConsole.WriteLine();
                AnsiConsole.Status()
                    .Spinner(Spinner.Known.Dots)
                    .SpinnerStyle(Style.Parse("deepskyblue1"))
                    .Start("Testing connection...", ctx =>
                    {
                        System.Threading.Thread.Sleep(800);
                        connected = DB.TestConnection(connStr);
                    });

                if (connected)
                {
                    DB.Configure(connStr);
                    AnsiConsole.MarkupLine("[bold green]✔ Connected successfully![/]");
                    System.Threading.Thread.Sleep(1000);
                }
                else
                {
                    AnsiConsole.MarkupLine("[bold red]✘ Connection failed. Please check your settings and try again.[/]");
                    AnsiConsole.WriteLine();
                }
            }

            // ── Main Menu Loop ────────────────────────────────────────────
            while (true)
            {
                AnsiConsole.Clear();
                AnsiConsole.Write(new FigletText("E-Cey EV").Color(Color.DeepSkyBlue1));
                AnsiConsole.Write(new Rule("[bold deepskyblue1]Main Menu[/]").RuleStyle("deepskyblue1"));
                AnsiConsole.WriteLine();

                // Stats panel
                try { ShowQuickStats(); } catch { }

                AnsiConsole.WriteLine();

                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[bold cyan]Select a module:[/]")
                        .PageSize(15)
                        .AddChoiceGroup("👥 Customers", new[]
                        {
                            "Automotive Companies",
                            "Private Buyers"
                        })
                        .AddChoiceGroup("📦 Orders & Payments", new[]
                        {
                            "Orders",
                            "Payments"
                        })
                        .AddChoiceGroup("🚗 Vehicles", new[]
                        {
                            "Vehicle Models",
                            "Manufactured Vehicles"
                        })
                        .AddChoiceGroup("🚢 Logistics", new[]
                        {
                            "Logistics",
                            "Destinations"
                        })
                        .AddChoiceGroup("⚙ System", new[]
                        {
                            "Cities",
                            "Reports & Summaries",
                            "Exit"
                        }));

                switch (choice)
                {
                    case "Automotive Companies":  AutomotiveCompanyUI.Show(); break;
                    case "Private Buyers":        PrivateBuyerUI.Show();      break;
                    case "Orders":                OrderUI.Show();             break;
                    case "Payments":              PaymentUI.Show();           break;
                    case "Vehicle Models":        VehicleModelUI.Show();      break;
                    case "Manufactured Vehicles": VehicleUI.Show();           break;
                    case "Logistics":             LogisticUI.Show();          break;
                    case "Destinations":          DestinationUI.Show();       break;
                    case "Cities":                CityUI.Show();              break;
                    case "Reports & Summaries":   ReportsUI.Show();           break;
                    case "Exit":
                        AnsiConsole.Clear();
                        AnsiConsole.Write(new FigletText("Goodbye!").Color(Color.DeepSkyBlue1));
                        AnsiConsole.MarkupLine("[grey]E-Cey EV Manufacturing System — Session ended.[/]");
                        AnsiConsole.WriteLine();
                        return;
                }
            }
        }

        static void ShowQuickStats()
        {
            using var conn = DB.GetConnection();

            int customers = 0, orders = 0, vehicles = 0, logistics = 0;

            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM CUSTOMER", conn))
                customers = (int)cmd.ExecuteScalar()!;
            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM [ORDER]", conn))
                orders = (int)cmd.ExecuteScalar()!;
            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM VEHICLE", conn))
                vehicles = (int)cmd.ExecuteScalar()!;
            using (var cmd = new Microsoft.Data.SqlClient.SqlCommand("SELECT COUNT(*) FROM LOGISTIC", conn))
                logistics = (int)cmd.ExecuteScalar()!;

            var grid = new Grid().AddColumn().AddColumn().AddColumn().AddColumn();
            grid.AddRow(
                new Panel($"[bold deepskyblue1]{customers}[/]\n[grey]Customers[/]").BorderColor(Color.DeepSkyBlue1).Padding(1,0),
                new Panel($"[bold green]{orders}[/]\n[grey]Orders[/]").BorderColor(Color.Green).Padding(1,0),
                new Panel($"[bold yellow]{vehicles}[/]\n[grey]Vehicles[/]").BorderColor(Color.Yellow).Padding(1,0),
                new Panel($"[bold magenta]{logistics}[/]\n[grey]Logistics[/]").BorderColor(Color.Magenta1).Padding(1,0)
            );
            AnsiConsole.Write(grid);
        }
    }
}
