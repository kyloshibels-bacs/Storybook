using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Shared "boxes" for every screen: banners, message boxes, tables, tier menus
    /// and the boxed typing field. No emojis or icons.
    /// This is the only place the theme colors are defined: change DefaultPrimary / Accent
    /// here to re-theme the whole app (Program, AuthService and MenuBox read from here).
    /// </summary>
    internal static class Ui
    {
        private const string DefaultPrimary = "teal";

        /// <summary>Border color of the current screen. Changes per role while a portal is open.</summary>
        public static string Primary { get; private set; } = DefaultPrimary;
        public const string Accent = "yellow";

        /// <summary>Picks the border color for a role. Student keeps the default color.</summary>
        public static void SetTheme(string role)
        {
            switch (role)
            {
                case "Teacher": Primary = "dodgerblue1"; break;
                case "Parent": Primary = "mediumpurple"; break;
                default: Primary = DefaultPrimary; break;
            }
        }

        public static void ResetTheme()
        {
            Primary = DefaultPrimary;
        }

        /// <summary>Color used for a difficulty tier everywhere: Easy green, Medium blue, Difficult red.</summary>
        public static string TierColor(string tier)
        {
            if ("Easy".Equals(tier, StringComparison.OrdinalIgnoreCase)) return "green";
            if ("Medium".Equals(tier, StringComparison.OrdinalIgnoreCase)) return "deepskyblue1";
            return "red";
        }

        /// <summary>The tier name wrapped in its color markup, ready for a table cell.</summary>
        public static string TierMarkup(string tier)
        {
            return $"[{TierColor(tier)}]{Markup.Escape(tier ?? "")}[/]";
        }

        private const int PillWidth = 40;

        // ---------- Banners and message boxes ----------

        /// <summary>A centered title box. Both texts are plain text (escaped for you).</summary>
        public static void Banner(string title, string subtitle = null)
        {
            string text = $"[bold {Accent}]{Markup.Escape(title)}[/]";
            if (!string.IsNullOrEmpty(subtitle))
                text += $"\n[grey]{Markup.Escape(subtitle)}[/]";

            AnsiConsole.Write(Align.Center(
                new Panel(Align.Center(new Markup(text)))
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(3, 0)));
            AnsiConsole.WriteLine();
        }

        /// <summary>A centered box with a yellow header. body is Spectre markup: escape user text with InputHelper.Esc.</summary>
        public static void Box(string header, string body)
        {
            AnsiConsole.Write(Align.Center(
                new Panel(new Markup($"[{Accent}]{body}[/]"))
                    .Header($"[bold {Accent}] {Markup.Escape(header)} [/]")
                    .HeaderAlignment(Justify.Center)
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 0)));
        }

        public static void Note(string body) { Box("Note", body); }
        public static void Success(string body) { Box("Success", body); }
        public static void Error(string body) { Box("Error", body); }

        /// <summary>A wide box for long text such as a story. Content is plain text.</summary>
        public static void TextBox(string header, string content)
        {
            AnsiConsole.Write(
                new Panel(new Markup(Markup.Escape(content ?? "")))
                    .Header($"[bold {Accent}] {Markup.Escape(header)} [/]")
                    .HeaderAlignment(Justify.Center)
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 1)
                    .Expand());
        }

        // ---------- Tables ----------

        private static readonly string[] HeaderColors = { "yellow", "cyan1", "springgreen1", "magenta", "deepskyblue1", "gold1" };

        /// <summary>A rounded table with distinct bright colors for each column heading across all grades and views.</summary>
        public static Table NewTable(params string[] columns)
        {
            var table = new Table().Border(TableBorder.Rounded).BorderColor(Style.Parse(Primary).Foreground);
            for (int i = 0; i < columns.Length; i++)
            {
                string color = HeaderColors[i % HeaderColors.Length];
                table.AddColumn(new TableColumn($"[bold {color}]{Markup.Escape(columns[i])}[/]"));
            }
            return table;
        }

        public static void ShowTable(Table table)
        {
            AnsiConsole.Write(Align.Center(table));
            AnsiConsole.WriteLine();
        }

        // ---------- Menus ----------

        /// <summary>Boxed menu. headerTitle is plain text; headerMarkup is Spectre markup. Returns the chosen index.</summary>
        public static int Choose(string boxTitle, IList<string> items, string headerTitle = null, string headerMarkup = null)
        {
            return MenuBox.Show(boxTitle, items.ToArray(), null,
                headerTitle == null ? null : Markup.Escape(headerTitle), headerMarkup);
        }

        /// <summary>Easy / Medium / Difficult / Back menu. Returns the tier, or null when the user picks the last (back) item.</summary>
        public static string ChooseTier(string boxTitle, string headerTitle, string headerMarkup, string backLabel = "Back")
        {
            string[] items = { "Easy", "Medium", "Difficult", backLabel };
            int pick = Choose(boxTitle, items, headerTitle, headerMarkup);
            return pick >= 3 ? null : items[pick];
        }

        // ---------- Boxed typing field ----------

        /// <summary>
        /// Draws a card with one input field and lets the user type inside it.
        /// Enter accepts, Backspace deletes. context is Spectre markup shown above the field.
        /// Returns the typed text (trimmed). An empty answer is only accepted when allowEmpty is true.
        /// </summary>
        public static string Ask(string title, string label, string hint = null, string message = null,
                          string context = null, int maxLength = 40, bool allowEmpty = false, bool clear = true)
        {
            var typed = new StringBuilder();
            bool escaped = false;

            if (clear) AnsiConsole.Clear();

            IRenderable Build()
            {
                var all = new List<IRenderable>();

                string head = $"[bold {Accent}]{Markup.Escape(title)}[/]";
                all.Add(Align.Center(
                    new Panel(Align.Center(new Markup(head)))
                        .Border(BoxBorder.Rounded)
                        .BorderStyle(Style.Parse(Primary))
                        .Padding(3, 0)));


                if (!string.IsNullOrEmpty(context))
                {
                    all.Add(new Markup(context));
                    all.Add(new Markup(" "));
                }

                var card = new Panel(new Markup(Pill(typed.ToString(), label)))
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 1);
                all.Add(Align.Center(card));

                if (message != null)
                    all.Add(Align.Center(new Markup($"[{Accent}]{message}[/]")));
                else if (hint != null)
                    all.Add(Align.Center(new Markup($"[grey]{Markup.Escape(hint)}[/]")));

                all.Add(Align.Center(new Markup("[grey]Enter to confirm   |   Esc or B to go back[/]")));
                return new Rows(all);
            }

            AnsiConsole.Live(Build()).AutoClear(false).Start(ctx =>
            {
                while (true)
                {
                    ctx.UpdateTarget(Build());
                    ctx.Refresh();

                    ConsoleKeyInfo key = Console.ReadKey(true);

                    if (key.Key == ConsoleKey.Escape)
                    {
                        escaped = true;
                        break;
                    }
                    else if (key.Key == ConsoleKey.Enter)
                    {
                        if (typed.Length > 0 || allowEmpty) break;
                    }
                    else if (key.Key == ConsoleKey.Backspace)
                    {
                        if (typed.Length > 0) typed.Length--;
                    }
                    else if (!char.IsControl(key.KeyChar) && typed.Length < maxLength)
                    {
                        typed.Append(key.KeyChar);
                    }
                }
            });

            if (escaped) return "B"; // Standardizes Escape to be treated like typing 'B' / back across UI helpers

            return typed.ToString().Trim();
        }

        private static string Pill(string value, string label)
        {
            if (value.Length == 0)
            {
                return $"[black on {Accent}] ▌[/]" +
                       $"[grey37 on {Accent}]{Markup.Escape(Fit(label, PillWidth - 1))} [/]";
            }
            return $"[black on {Accent}] {Markup.Escape(Fit(value + "▌", PillWidth))} [/]";
        }

        /// <summary>Pads to the width, or keeps the last characters when the text is too long.</summary>
        private static string Fit(string text, int width)
        {
            return text.Length > width ? text.Substring(text.Length - width) : text.PadRight(width);
        }

        // ---------- Waiting ----------

        /// <summary>Shows a small boxed hint and waits for Enter.</summary>
        public static void Pause(string message = "Press Enter to continue...")
        {
            AnsiConsole.WriteLine();
            AnsiConsole.Write(Align.Center(
                new Panel(new Markup($"[{Accent}]{Markup.Escape((message ?? "").Trim())}[/]"))
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 0)));

            while (Console.ReadKey(true).Key != ConsoleKey.Enter) { }
        }
    }
}