using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace StorybookSpellingApp
{
    public class Program
    {
        private const string LoginChoice = "Login (Student / Parent / Teacher)";
        private const string TeacherChoice = "Register as Teacher";
        private const string ParentChoice = "Register as Parent & Student";
        private const string ExitChoice = "Exit Application";

        // Theme colors come from Ui.cs, so the whole app stays in sync.
        private static string Primary => Ui.Primary;
        private const string Accent = Ui.Accent;

        // Solid block letters (5 rows each) used for the big title.
        private static readonly Dictionary<char, string[]> BlockFont = new Dictionary<char, string[]>
        {
            ['S'] = new[] { " ████", "█    ", " ███ ", "    █", "████ " },
            ['T'] = new[] { "█████", "  █  ", "  █  ", "  █  ", "  █  " },
            ['O'] = new[] { " ███ ", "█   █", "█   █", "█   █", " ███ " },
            ['R'] = new[] { "████ ", "█   █", "████ ", "█  █ ", "█   █" },
            ['Y'] = new[] { "█   █", " █ █ ", "  █  ", "  █  ", "  █  " },
            ['B'] = new[] { "████ ", "█   █", "████ ", "█   █", "████ " },
            ['K'] = new[] { "█   █", "█  █ ", "███  ", "█  █ ", "█   █" }
        };

        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            FileManager.InitializeFiles();

            string[] items = { LoginChoice, TeacherChoice, ParentChoice, ExitChoice };


            bool running = true;
            while (running)
            {
                try
                {
                    AnsiConsole.Clear();
                    ShowTitle();
                    int pick = MenuBox.Show("What would you like to do?", items);
                    switch (items[pick])
                    {
                        case LoginChoice:
                            User user = AuthService.Login();
                            if (user != null)
                            {
                                // Polymorphism: the User object decides which Portal to create
                                Portal portal = user.CreatePortal();   // Teacher, Parent or Student portal
                                Ui.SetTheme(user.Role);       // each role gets its own border color
                                try { portal.ShowMenu(); }
                                finally { Ui.ResetTheme(); }  // back to the default color on logout
                            }
                            break;

                        case TeacherChoice:
                            AuthService.CreateTeacherAccount();
                            break;

                        case ParentChoice:
                            AuthService.RegisterParentAndChild();
                            break;

                        case ExitChoice:
                            running = false;
                            AnsiConsole.Clear();
                            Ui.Banner("Thank you for using the Storybook Spelling App!");
                            break;
                    }
                }
                catch (Exception ex)
                {
                    InputHelper.ShowError("Unexpected error: " + ex.Message);
                    InputHelper.Pause();
                }
            }
        }

        /// <summary>Big color-filled title and the welcome box.</summary>
        private static void ShowTitle()
        {
            int width = 80;
            try { width = Console.WindowWidth; }
            catch (Exception) { }

            if (width >= 60)
                AnsiConsole.Write(Align.Center(new Markup(BuildBlockTitle("STORYBOOK"))));
            else
                AnsiConsole.Write(new Rule($"[bold {Primary}]STORYBOOK[/]"));

            AnsiConsole.WriteLine();

            AnsiConsole.Write(
                new Panel(Align.Center(new Markup(
                    $"[bold {Accent}]KIDS' STORYBOOK SPELLING & VOCABULARY APP[/]\n" +
                    "[grey]Learn to spell, read stories, build your vocabulary[/]")))
                    .Header($"[bold {Accent}]Welcome![/]")
                    .HeaderAlignment(Justify.Center)
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(1, 0));

            AnsiConsole.WriteLine();
        }

        /// <summary>Builds the title from solid blocks, alternating the two theme colors letter by letter.</summary>
        private static string BuildBlockTitle(string text)
        {
            var sb = new StringBuilder();
            for (int row = 0; row < 5; row++)
            {
                for (int i = 0; i < text.Length; i++)
                {
                    string color = i % 2 == 0 ? Primary : Accent;
                    string[] glyph = BlockFont[text[i]];
                    sb.Append($"[{color}]{glyph[row]}[/]");
                    if (i < text.Length - 1) sb.Append(' ');
                }
                if (row < 4) sb.Append('\n');
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// A centered, boxed, colored menu that the main screen and every portal share.
    /// Up/Down move, Enter selects, number keys 1-9 jump to an item.
    /// </summary>
    internal static class MenuBox
    {
        private static string Primary => Ui.Primary;
        private const string Accent = Ui.Accent;

        /// <summary>
        /// Shows the menu and returns the index of the chosen item.
        /// headerTitle / headerMarkup (optional) draw a small centered box above the menu,
        /// e.g. "Welcome, kyle" and "STUDENT PORTAL - GRADE 1". headerMarkup is Spectre markup,
        /// so escape any user text with InputHelper.Esc.
        /// </summary>
        public static int Show(string boxTitle, string[] items, string[] icons = null,
               string headerTitle = null, string headerMarkup = null,
               bool allowEscape = false)
        {
            // Never let the box be narrower than its title (plus a little room for the header padding)
            int textWidth = Math.Max(items.Max(i => i.Length), boxTitle.Length + 2);
            int selected = 0;
            int top = 0;                                   // first visible item (long lists scroll)
            int visible = Math.Min(items.Length, 10);      // at most 10 rows shown at once

            IRenderable Build()
            {
                var parts = new List<IRenderable>();

                if (headerMarkup != null)
                {
                    var head = new Panel(Align.Center(new Markup(headerMarkup)))
                        .Border(BoxBorder.Rounded)
                        .BorderStyle(Style.Parse(Primary))
                        .Padding(2, 0);
                    if (headerTitle != null)
                        head.Header($"[bold {Accent}] {headerTitle} [/]").HeaderAlignment(Justify.Center);

                    parts.Add(Align.Center(head));
                    parts.Add(new Markup(" "));
                }

                if (selected < top) top = selected;
                else if (selected >= top + visible) top = selected - visible + 1;

                var rows = new List<IRenderable>();
                if (top > 0) rows.Add(new Markup("[grey]   ...[/]"));
                for (int i = top; i < top + visible; i++)
                {
                    string text = Markup.Escape(items[i].PadRight(textWidth));
                    string icon = (icons != null && i < icons.Length) ? icons[i] + "  " : "";

                    if (i == selected)
                        rows.Add(new Markup($"[black on {Accent}] ▶ {icon}{text} [/]"));
                    else
                        rows.Add(new Markup($"   {icon}{text} "));
                }
                if (top + visible < items.Length) rows.Add(new Markup("[grey]   ...[/]"));

                var box = new Panel(new Rows(rows))
                    .Header($"[bold {Accent}] {Markup.Escape(boxTitle)} [/]")
                    .HeaderAlignment(Justify.Center)
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 1);

                parts.Add(Align.Center(box));
                parts.Add(Align.Center(new Markup(allowEscape
                    ? "[grey]Up and down arrows to move  |  Enter to select  |  Esc to go back[/]"
                    : "[grey]Up and down arrows to move  |  Enter to select[/]")));
                return new Rows(parts);
            }

            AnsiConsole.Live(Build()).AutoClear(false).Start(ctx =>
            {
                while (true)
                {
                    ctx.UpdateTarget(Build());
                    ctx.Refresh();

                    ConsoleKeyInfo key = Console.ReadKey(true);

                    if (key.Key == ConsoleKey.UpArrow)
                        selected = (selected + items.Length - 1) % items.Length;
                    else if (key.Key == ConsoleKey.DownArrow)
                        selected = (selected + 1) % items.Length;
                    else if (key.KeyChar >= '1' && key.KeyChar <= '9' && key.KeyChar - '1' < items.Length)
                        selected = key.KeyChar - '1';
                    else if (key.Key == ConsoleKey.Enter)
                        break;
                    else if (allowEscape && key.Key == ConsoleKey.Escape)
                    {
                        selected = -1;
                        break;
                    }
                }
            });

            return selected;
        }
    }
}