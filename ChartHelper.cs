using Spectre.Console;
using System.Collections.Generic;
using System;
using System.Linq;

namespace StorybookSpellingApp
{
    internal static class ChartHelper
    {
        // Bar colors: change these three lines to re-color every graph.
        private const string High = "green";    // 80% and above
        private const string Mid = "deepskyblue1";  // 50-79%
        private const string Low = "red";       // below 50%

        private static string BandColor(double percent)
        {
            return percent >= 80 ? High : percent >= 50 ? Mid : Low;
        }

        private static void WriteLegend()
        {
            AnsiConsole.MarkupLine($"[{High}]■[/] 80%+   [{Mid}]■[/] 50-79%   [{Low}]■[/] below 50%");
        }

        /// <summary>Progress chart with a summary line and a colored bar per quiz.</summary>
        public static void ShowProgressChart(string title, IList<(string label, double percent)> items)
        {
            if (items.Count == 0) return;

            double latest = items[items.Count - 1].percent;
            double best = items.Max(i => i.percent);
            double average = items.Average(i => i.percent);

            AnsiConsole.Write(
            new Panel(new Markup(
                $"Latest: [bold]{latest:0}%[/]   Best: [bold]{best:0}%[/]   Average: [bold]{average:0}%[/]"))
                .Border(BoxBorder.Rounded)
                .BorderStyle(Style.Parse(Ui.Primary))
                .Padding(2, 0));

            var chart = new BarChart()
                .Width(60)
                .Label($"[bold springgreen1]{title}[/]")
                .CenterLabel()
                .WithMaxValue(100);

            foreach (var item in items)
            {
                double p = Math.Round(item.percent, 0);
                chart.AddItem(item.label, p, Style.Parse(BandColor(p)).Foreground);
            }

            AnsiConsole.Write(chart);
            WriteLegend();
            AnsiConsole.WriteLine();
        }

        /// <summary>One stacked bar showing the share of each tier, with counts in the legend.</summary>
        public static void ShowTierBreakdown(string title, int easy, int medium, int difficult)
        {
            AnsiConsole.Write(new Rule($"[bold magenta]{title}[/]").RuleStyle(Style.Parse(Ui.Primary)).LeftJustified());
            AnsiConsole.Write(
            new BreakdownChart()
            .Width(60)
            .ShowTagValues()
            .AddItem("Easy", easy, Style.Parse(High).Foreground)
            .AddItem("Medium", medium, Style.Parse(Mid).Foreground)
            .AddItem("Difficult", difficult, Style.Parse(Low).Foreground));
            AnsiConsole.WriteLine();
        }

        /// <summary>Class comparison chart with aligned columns: name, bar, percent, status tag.</summary>
        public static void ShowClassChart(string title, IList<(string label, double percent)> items)
        {
            if (items.Count == 0) return;

            const int BarWidth = 40;

            double average = items.Average(i => i.percent);
            var top = items.OrderByDescending(i => i.percent).First();
            int needHelp = items.Count(i => i.percent < 50);

            AnsiConsole.Write(
                new Panel(new Markup(
                    $"Class average: [bold]{average:0}%[/]   Top: [bold]{InputHelper.Esc(top.label)} ({top.percent:0}%)[/]   Need help: [bold yellow]{needHelp}[/]"))
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Ui.Primary))
                    .Padding(2, 0));

            AnsiConsole.Write(new Rule($"[bold deepskyblue1]{title}[/]").RuleStyle(Style.Parse(Ui.Primary)));

            var grid = new Grid();
            grid.AddColumn(new GridColumn().NoWrap().PadRight(2));
            grid.AddColumn(new GridColumn().NoWrap());
            grid.AddColumn(new GridColumn().NoWrap().PadLeft(1));
            grid.AddColumn(new GridColumn().NoWrap().PadLeft(1));

            foreach (var item in items.OrderByDescending(i => i.percent))
            {
                double p = Math.Round(item.percent, 0);
                string color = BandColor(p);
                string tag = p >= 80 ? $"[{High}]great[/]" : p < 50 ? $"[{Low}]needs help[/]" : "";

                int filled = (int)Math.Round(p / 100.0 * BarWidth);
                string bar = $"[{color}]{new string('█', filled)}[/][grey]{new string('░', BarWidth - filled)}[/]";

                grid.AddRow(InputHelper.Esc(item.label), bar, $"[bold]{p:0}%[/]", tag);
            }

            AnsiConsole.Write(grid);
            AnsiConsole.WriteLine();
            WriteLegend();
            AnsiConsole.WriteLine();
        }
        /// <summary>Family chart for the parent portal. A null percent means the child has no quizzes yet.</summary>
        public static void ShowFamilyChart(string title, IList<(string label, double? percent)> items)
        {
            if (items.Count == 0) return;

            const int BarWidth = 40;

            var scored = items.Where(i => i.percent.HasValue).ToList();
            string summary = scored.Count == 0
                ? "No quizzes taken yet"
                : $"Family average: [bold]{scored.Average(i => i.percent.Value):0}%[/]   " +
                  $"Children: [bold]{items.Count}[/]   " +
                  $"Need practice: [bold yellow]{scored.Count(i => i.percent.Value < 50)}[/]";

            AnsiConsole.Write(new Panel(new Markup(summary)).Border(BoxBorder.Rounded).BorderStyle(Style.Parse(Ui.Primary)).Padding(2, 0));
            AnsiConsole.Write(new Rule($"[bold yellow]{title}[/]").RuleStyle(Style.Parse(Ui.Primary)));

            var grid = new Grid();
            grid.AddColumn(new GridColumn().NoWrap().PadRight(2));
            grid.AddColumn(new GridColumn().NoWrap());
            grid.AddColumn(new GridColumn().NoWrap().PadLeft(1));
            grid.AddColumn(new GridColumn().NoWrap().PadLeft(1));

            foreach (var item in items.OrderByDescending(i => i.percent ?? -1))
            {
                if (!item.percent.HasValue)
                {
                    grid.AddRow(
                        InputHelper.Esc(item.label),
                        $"[grey]{new string('░', BarWidth)}[/]",
                        "[grey]-[/]",
                        "[grey]no quizzes yet[/]");
                    continue;
                }

                double p = Math.Round(item.percent.Value, 0);
                string color = BandColor(p);
                string tag = p >= 80 ? $"[{High}]great[/]" : p < 50 ? $"[{Low}]needs practice[/]" : "";
                int filled = (int)Math.Round(p / 100.0 * BarWidth);
                string bar = $"[{color}]{new string('█', filled)}[/][grey]{new string('░', BarWidth - filled)}[/]";

                grid.AddRow(InputHelper.Esc(item.label), bar, $"[bold]{p:0}%[/]", tag);
            }

            AnsiConsole.Write(grid);
            AnsiConsole.WriteLine();
            WriteLegend();
            AnsiConsole.WriteLine();
        }
    }
}