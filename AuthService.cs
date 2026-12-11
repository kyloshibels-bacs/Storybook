using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Handles login and account creation (Teacher, Parent and Student accounts).
    /// Every screen is a rounded "login card" in a teal and yellow theme.
    /// You type directly inside the highlighted field on the card.
    /// </summary>
    internal static class AuthService
    {
        private const int MaxAttempts = 3;
        private const int FieldWidth = 34;   // width of the input pill (text part)
        private const int MaxInput = 40;     // most characters a field accepts
        private const string BackToken = "\u001B";

        // Theme colors: change these two lines to re-theme every screen.
        private const string Primary = "teal";
        private const string Accent = "yellow";

        // ==========================================
        // CARD DRAWING + INLINE TYPING
        // ==========================================
        private sealed class FormField
        {
            public readonly string Label;
            public readonly bool Secret;
            public readonly string Hint;
            public string Value = "";

            public FormField(string label, bool secret = false, string hint = null)
            {
                Label = label;
                Secret = secret;
                Hint = hint;
            }
        }

        private sealed class Form
        {
            private readonly string _title;
            private readonly string _subtitle;
            private readonly string _button;
            public readonly FormField[] Fields;

            public Form(string title, string subtitle, string button, params FormField[] fields)
            {
                _title = title;
                _subtitle = subtitle;
                _button = button;
                Fields = fields;
            }

            /// <summary>
            /// Highlights this field on the card and lets the user type inside it.
            /// Enter accepts, Backspace deletes. Returns the typed text.
            /// </summary>
            public string Ask(int index, string message = null)
            {
                var typed = new StringBuilder();
                bool escaped = false;                 // NEW
                Fields[index].Value = "";

                AnsiConsole.Clear();
                AnsiConsole.Live(Build(index, message)).AutoClear(false).Start(ctx =>
                {
                    while (true)
                    {
                        ctx.UpdateTarget(Build(index, message));
                        ctx.Refresh();

                        ConsoleKeyInfo key = Console.ReadKey(true);

                        if (key.Key == ConsoleKey.Escape)          // NEW
                        {
                            escaped = true;
                            break;
                        }
                        else if (key.Key == ConsoleKey.Enter)      // was "if", now "else if"
                        {
                            if (typed.Length > 0) break;      // empty field: keep waiting
                        }
                        else if (key.Key == ConsoleKey.Backspace)
                        {
                            if (typed.Length > 0) typed.Length--;
                        }
                        else if (!char.IsControl(key.KeyChar) && typed.Length < MaxInput)
                        {
                            typed.Append(key.KeyChar);
                        }

                        Fields[index].Value = typed.ToString();
                    }
                });

                if (escaped) return BackToken;            // NEW

                string answer = typed.ToString();
                return Fields[index].Secret ? answer : answer.Trim();
            }

            private IRenderable Build(int active, string message)
            {
                var all = new List<IRenderable>();

                // title box on top of the card
                string head = $"[bold {Accent}]{Markup.Escape(_title)}[/]";
                if (!string.IsNullOrEmpty(_subtitle))
                    head += $"\n[grey]{Markup.Escape(_subtitle)}[/]";
                all.Add(Align.Center(
                    new Panel(Align.Center(new Markup(head)))
                        .Border(BoxBorder.Rounded)
                        .BorderStyle(Style.Parse(Primary))
                        .Padding(3, 0)));

                // the card: input pills + a button
                var rows = new List<IRenderable>();
                for (int i = 0; i < Fields.Length; i++)
                {
                    rows.Add(new Markup(Pill(Fields[i], i == active)));
                    rows.Add(new Markup(" "));
                }

                string button = CenterText(_button, FieldWidth + 2);
                rows.Add(new Markup($"[bold white on {Primary}]{Markup.Escape(button)}[/]"));

                all.Add(Align.Center(
                    new Panel(new Rows(rows))
                        .Border(BoxBorder.Rounded)
                        .BorderStyle(Style.Parse(Primary))
                        .Padding(2, 1)));

                // under the card: an error if there is one, otherwise a hint for this field
                if (message != null)
                    all.Add(Align.Center(new Markup(message)));
                else if (Fields[active].Hint != null)
                    all.Add(Align.Center(new Markup($"[grey]{Markup.Escape(Fields[active].Hint)}[/]")));

                all.Add(Align.Center(new Markup("[grey]Enter to continue   |   Esc to go back[/]")));

                return new Rows(all);
            }

            /// <summary>One input pill. The active one is yellow and shows a cursor.</summary>
            private static string Pill(FormField f, bool active)
            {
                bool empty = f.Value.Length == 0;
                string shown = f.Secret ? new string('•', f.Value.Length) : f.Value;

                if (active)
                {
                    if (empty)
                    {
                        // cursor first, then the field name in grey as a placeholder
                        return $"[black on {Accent}] ▌[/]" +
                               $"[grey37 on {Accent}]{Markup.Escape(Fit(f.Label, FieldWidth - 1))} [/]";
                    }
                    return $"[black on {Accent}] {Markup.Escape(Fit(shown + "▌", FieldWidth))} [/]";
                }

                return empty
                    ? $"[grey50 on grey85] {Markup.Escape(Fit(f.Label, FieldWidth))} [/]"
                    : $"[black on grey85] {Markup.Escape(Fit(shown, FieldWidth))} [/]";
            }
        }

        /// <summary>Pads to the width, or keeps the last characters when the text is too long.</summary>
        private static string Fit(string text, int width)
        {
            return text.Length > width ? text.Substring(text.Length - width) : text.PadRight(width);
        }

        private static string CenterText(string text, int width)
        {
            if (text.Length >= width) return text;
            int left = (width - text.Length) / 2;
            return new string(' ', left) + text + new string(' ', width - text.Length - left);
        }

        // ==========================================
        // LOGIN
        // ==========================================
        /// <summary>Returns the logged-in user, or null if login failed or was cancelled.</summary>
        public static User Login()
        {
            List<User> users = FileManager.LoadUsers();
            string message = null;

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                var form = new Form("USER LOGIN", "Student / Parent / Teacher", "LOGIN",
                    new FormField("Username"),
                    new FormField("Password", true));


                string username = form.Ask(0, message);
                if (username == BackToken)
                {
                    AnsiConsole.Clear();
                    return null;
                }
                form.Fields[0].Value = username;

                string password = form.Ask(1, message);
                if (password == BackToken)
                {
                    // Esc on the password: return to the username without using up an attempt
                    message = null;
                    attempt--;
                    continue;
                }
                User user = users.Find(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
                if (user != null && user.CheckPassword(password))
                {
                    AnsiConsole.Clear();
                    return user;
                }

                int left = MaxAttempts - attempt;
                message = $"[{Accent}]Invalid username or password! Attempts left: {left}[/]";
            }

            AnsiConsole.Clear();
            Ui.Error("Invalid username or password!\nToo many failed attempts.");
            InputHelper.Pause("Press Enter to return...");
            AnsiConsole.Clear();
            return null;
        }

        // ==========================================
        // PASSWORD CONFIRMATION (used before deleting an account)
        // ==========================================
        /// <summary>
        /// Asks the logged-in user to type their password again.
        /// Returns true only if it is correct. Esc or 3 wrong tries returns false.
        /// </summary>
        public static bool ConfirmPassword(User user, string title, string subtitle)
        {
            string message = null;

            for (int attempt = 1; attempt <= MaxAttempts; attempt++)
            {
                var form = new Form(title, subtitle, "CONFIRM",
                    new FormField("Password", true));

                string password = form.Ask(0, message);
                if (password == BackToken)
                {
                    AnsiConsole.Clear();
                    return false;
                }

                if (user.CheckPassword(password))
                {
                    AnsiConsole.Clear();
                    return true;
                }

                message = $"[{Accent}]Wrong password! Attempts left: {MaxAttempts - attempt}[/]";
            }

            AnsiConsole.Clear();
            return false;
        }

        // ==========================================
        // REGISTRATION
        // ==========================================
        /// <summary>Registers a new teacher who handles one grade level (1-3).</summary>
        public static bool CreateTeacherAccount()
        {
            List<User> users = FileManager.LoadUsers();

            var form = new Form("CREATE TEACHER ACCOUNT", "Teacher registration", "REGISTER",
                new FormField("Username", hint: "3-25 letters or numbers"),
                new FormField("Grade level (1-3)", hint: "The grade you teach: 1, 2 or 3"),
                new FormField("Password", true, "At least 4 characters"),
                new FormField("Confirm password", true));

            if (!AskUsername(form, 0, users)) return Cancelled();
            string username = form.Fields[0].Value;

            int grade = AskGrade(form, 1, "Which grade do you teach?");
            if (grade < 0) return Cancelled();

            // CreateTeacherAccount
            string password = AskPassword(form, 2, 3);
            if (password == null) return Cancelled();

            Teacher teacher = new Teacher(username, User.HashPassword(password), grade);
            if (FileManager.SaveUser(teacher))
            {
                ShowSuccess($"Teacher '{username}' (Grade {grade}) registered successfully!");
                return true;
            }

            AnsiConsole.Clear();
            InputHelper.Pause();
            return false;
        }

        /// <summary>Registers a parent together with the first child (a student account).</summary>
        public static bool RegisterParentAndChild()
        {
            List<User> users = FileManager.LoadUsers();

            var parentForm = new Form("PARENT & STUDENT REGISTRATION", "Step 1 of 2 - Parent account", "NEXT",
                new FormField("Parent username", hint: "3-25 letters or numbers"),
                new FormField("Parent password", true, "At least 4 characters"),
                new FormField("Confirm password", true));

            if (!AskUsername(parentForm, 0, users)) return Cancelled();
            string parentUsername = parentForm.Fields[0].Value;

            string parentPassword = AskPassword(parentForm, 1, 2);
            if (parentPassword == null) return Cancelled();

            Student child = AskChild(users, parentUsername, parentUsername, "Step 2 of 2 - Your child's account");
            if (child == null) return Cancelled();

            Parent parent = new Parent(parentUsername, User.HashPassword(parentPassword));

            bool parentSaved = FileManager.SaveUser(parent);
            bool childSaved = parentSaved && FileManager.SaveUser(child);

            if (parentSaved && childSaved)
            {
                ShowSuccess(
                    $"Success! Parent '{parentUsername}' and Child '{child.Username}' (Grade {child.GradeLevel}) are registered and linked!");
                return true;
            }

            AnsiConsole.Clear();
            Ui.Error("Error saving accounts to file.");
            InputHelper.Pause();
            return false;
        }

        /// <summary>A logged-in parent adds another child (student account) to their family.</summary>
        public static bool AddChild(Parent parent)
        {
            List<User> users = FileManager.LoadUsers();

            Student child = AskChild(users, parent.Username, parent.Username, "Add another child to your family");
            if (child == null) return Cancelled();

            if (FileManager.SaveUser(child))
            {
                ShowSuccess(
                    $"Child '{child.Username}' (Grade {child.GradeLevel}) added to your family!",
                    "Your child's teacher can add them to the class. Your child can log in with this username and password.");
                return true;
            }

            AnsiConsole.Clear();
            Ui.Error("Error saving the account to file.");
            InputHelper.Pause();
            return false;
        }

        // ==========================================
        // SHARED PROMPTS
        // ==========================================
        private static bool Cancelled()
        {
            AnsiConsole.Clear();
            return false;
        }

        private static void ShowSuccess(string line1, string line2 = null)
        {
            AnsiConsole.Clear();

            string text = $"[bold {Accent}]{Markup.Escape(line1)}[/]";
            if (line2 != null) text += $"\n[grey]{Markup.Escape(line2)}[/]";

            AnsiConsole.Write(Align.Center(
                new Panel(new Markup(text))
                    .Header($"[bold {Accent}] Success [/]")
                    .HeaderAlignment(Justify.Center)
                    .Border(BoxBorder.Rounded)
                    .BorderStyle(Style.Parse(Primary))
                    .Padding(2, 1)));

            InputHelper.Pause();
            AnsiConsole.Clear();
        }

        /// <summary>Asks for a valid, unused username. Returns false if the user typed 'B'.</summary>
        private static bool AskUsername(Form form, int index, List<User> users, string alsoTaken = null)
        {
            string message = null;
            while (true)
            {
                string username = form.Ask(index, message);
                // AskUsername
                if (username == BackToken) return false;

                if (!InputHelper.IsValidUsername(username))
                {
                    message = $"[{Accent}]Invalid username. Use 3-25 letters or numbers only.[/]";
                    continue;
                }

                bool taken = users.Exists(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase)) ||
                             (alsoTaken != null && username.Equals(alsoTaken, StringComparison.OrdinalIgnoreCase));
                if (taken)
                {
                    message = $"[{Accent}]That username is already taken.[/]";
                    continue;
                }

                form.Fields[index].Value = username;
                return true;
            }
        }

        /// <summary>Asks for a password and its confirmation. Returns the password.</summary>
        private static string AskPassword(Form form, int passwordIndex, int confirmIndex)
        {
            string message = null;
            while (true)
            {
                string password = form.Ask(passwordIndex, message);
                if (password == BackToken) return null;          // Esc on password: cancel

                if (password.Length < 4)
                {
                    message = $"[{Accent}]Password is too short (at least 4 characters).[/]";
                    continue;
                }
                form.Fields[passwordIndex].Value = password;

                string confirm = form.Ask(confirmIndex);
                if (confirm == BackToken)                         // Esc on confirm: retype the password
                {
                    form.Fields[passwordIndex].Value = "";
                    message = null;
                    continue;
                }
                if (confirm != password)
                {
                    // ...unchanged...
                    form.Fields[passwordIndex].Value = "";
                    form.Fields[confirmIndex].Value = "";
                    message = $"[{Accent}]Passwords do not match. Please try again.[/]";
                    continue;
                }

                form.Fields[confirmIndex].Value = confirm;
                return password;
            }
        }

        /// <summary>Shows a Grade 1/2/3 picker. Returns 1, 2 or 3, or -1 if the user pressed Esc.</summary>
        private static int AskGrade(Form form, int index, string question)
        {
            AnsiConsole.Clear();
            int pick = MenuBox.Show("Grade level",
                new[] { "Grade 1", "Grade 2", "Grade 3" }, null,
                "Choose a grade", question, allowEscape: true);
            AnsiConsole.Clear();

            if (pick < 0) return -1;

            int grade = pick + 1;
            form.Fields[index].Value = grade.ToString();   // so the later form screens show it
            return grade;
        }

        /// <summary>Asks for a child's username, grade and password. Returns null if the user goes back.</summary>
        private static Student AskChild(List<User> users, string parentUsername, string alsoTaken, string subtitle)
        {
            var form = new Form("CHILD'S ACCOUNT", subtitle, "REGISTER",
                new FormField("Child's username", hint: "3-25 letters or numbers"),
                new FormField("Grade level"),
                new FormField("Password", true, "At least 4 characters"),
                new FormField("Confirm password", true));

            if (!AskUsername(form, 0, users, alsoTaken)) return null;
            string username = form.Fields[0].Value;

            int grade = AskGrade(form, 1, "Which grade is your child in?");
            if (grade < 0) return null;

            string password = AskPassword(form, 2, 3);
            if (password == null) return null;
            return new Student(username, User.HashPassword(password), grade, "Unassigned", parentUsername);
        }
    }
}