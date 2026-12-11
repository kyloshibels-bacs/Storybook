using Spectre.Console;
using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Parent / guardian menu. Students in grades 1-3 usually cannot use the program alone,
    /// so a parent registers the children, practices together with them, and checks progress.
    /// A parent only ever sees their own children.
    /// </summary>
    public class ParentPortal : Portal, IQuizTaker, IChildManager
    {
        private readonly Parent _parent;


        public ParentPortal(Parent parent) : base(parent)
        {
            _parent = parent;
        }

        public override void ShowMenu()
        {
            string[] items = { "Add a Child's Account", "View My Children", "Read Storybooks to Children",
                       "Start Guided Quiz Mode", "View Children's Progress & History",
                       "Delete a Child's Account", "Delete My Account", "Logout" };

            bool logout = false;
            while (!logout)
            {
                AnsiConsole.Clear();

                int pick = MenuBox.Show("Choose an action", items, null,
                    $"Welcome, {InputHelper.Esc(_parent.Username)}",
                    "[bold]PARENT / GUARDIAN PORTAL[/]");

                switch (pick)
                {
                    case 0: AddChild(); break;
                    case 1: ViewChildren(); break;
                    case 2: ReadStoriesForChildMenu(); break;
                    case 3: RunQuiz(); break;
                    case 4: ViewHistory(); break;
                    case 5: DeleteChild(); break;
                    case 6: if (DeleteMyAccount()) logout = true; break;
                    default: AnsiConsole.Clear(); logout = true; break;
                }
            }
        }

        // ---------- IChildManager ----------
        public void AddChild()
        {
            AuthService.AddChild(_parent);
        }

        public void ViewChildren()
        {
            AnsiConsole.Clear();
            Ui.Banner("My children");

            List<Student> children = FileManager.LoadChildren(_parent);

            if (children.Count == 0)
            {
                Ui.Note("No children added yet. Choose 'Add a Child's Account' first.");
            }
            else
            {
                List<ScoreRecord> allScores = FileManager.LoadScores();

                var table = Ui.NewTable("Child", "Grade", "Teacher", "Class", "Status", "Quizzes");

                foreach (Student child in children.OrderBy(c => c.Username, StringComparer.OrdinalIgnoreCase))
                {
                    int quizzes = allScores.Count(r =>
                        r.StudentName.Equals(child.Username, StringComparison.OrdinalIgnoreCase));

                    string teacher = "-";
                    string className = "-";
                    string status = "[yellow]Waiting for teacher[/]";

                    if (child.IsAssigned)
                    {
                        teacher = InputHelper.Esc(child.TeacherName);
                        SchoolClass cls = FileManager.FindClassByCode(child.ClassCode);
                        if (cls != null) className = InputHelper.Esc(cls.ClassName);
                        status = "[green]In class[/]";
                    }

                    table.AddRow(
                        InputHelper.Esc(child.Username),
                        $"Grade {child.GradeLevel}",
                        teacher,
                        className,
                        status,
                        quizzes.ToString());
                }

                Ui.ShowTable(table);

                int waiting = children.Count(c => !c.IsAssigned);
                if (waiting > 0)
                    Ui.Note($"{waiting} child(ren) not in a class yet.\n[grey]Quizzes, stories and vocabulary unlock when the teacher adds them.[/]");
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        // ---------- account deletion ----------
        /// <summary>Lets the parent permanently delete one of their children's accounts.</summary>
        public void DeleteChild()
        {
            const string Title = "Delete a child's account";

            List<Student> children = FileManager.LoadChildren(_parent)
                .OrderBy(c => c.Username, StringComparer.OrdinalIgnoreCase)
                .ToList();

            AnsiConsole.Clear();

            if (children.Count == 0)
            {
                Ui.Banner(Title);
                Ui.Note("No child accounts found.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            var labels = children.Select(c => $"{c.Username} (Grade {c.GradeLevel})").ToList();
            labels.Add("Back");

            int index = Ui.Choose("Select a child's account to delete", labels,
                Title, "[bold]Warning: this cannot be undone[/]");

            if (index < 0 || index >= children.Count) return;

            Student target = children[index];
            int quizCount = FileManager.LoadScores(target.Username).Count;

            AnsiConsole.Clear();
            Ui.Banner(Title);
            if (!InputHelper.ConfirmYesNo(
                    $"Permanently delete '{target.Username}' and {quizCount} saved quiz record(s)? This cannot be undone."))
            {
                AnsiConsole.Clear();
                Ui.Banner(Title);
                Ui.Note("Delete cancelled.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            if (!AuthService.ConfirmPassword(_parent, "CONFIRM DELETE",
                    $"Enter your password to delete {target.Username}"))
            {
                AnsiConsole.Clear();
                Ui.Banner(Title);
                Ui.Note("Password not confirmed. Nothing was deleted.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            AnsiConsole.Clear();
            Ui.Banner(Title);

            bool ok = FileManager.DeleteUsers(new User[] { target });
            if (ok) FileManager.DeleteScoresOf(new[] { target.Username });

            if (ok) Ui.Success($"{InputHelper.Esc(target.Username)}'s account has been deleted.");
            else Ui.Error("Failed to delete the account.");

            InputHelper.Pause("Press Enter to continue...");
        }

        /// <summary>
        /// Lets the parent permanently delete their own account.
        /// Returns true if the account was deleted (the caller then logs out).
        /// </summary>
        private bool DeleteMyAccount()
        {
            const string Title = "Delete my account";

            List<Student> children = FileManager.LoadChildren(_parent);
            bool deleteChildren = false;

            AnsiConsole.Clear();

            if (children.Count > 0)
            {
                string names = string.Join(", ", children.Select(c => c.Username));
                string[] options =
                {
                    "Delete my account AND my children's accounts",
                    "Delete my account only (keep my children's accounts)",
                    "Back"
                };

                int pick = Ui.Choose("What should happen to your children's accounts?", options, Title,
                    $"[bold]You have {children.Count} child account(s)[/]\n[grey]{InputHelper.Esc(names)}[/]");

                if (pick < 0 || pick >= 2) return false;
                deleteChildren = pick == 0;
            }

            string question;
            if (children.Count == 0)
            {
                question = $"Permanently delete your parent account '{_parent.Username}'? This cannot be undone.";
            }
            else if (deleteChildren)
            {
                int quizCount = FileManager.LoadScores()
                    .Count(r => children.Any(c => c.Username.Equals(r.StudentName, StringComparison.OrdinalIgnoreCase)));
                question = $"Permanently delete your account, {children.Count} child account(s) and {quizCount} quiz record(s)? This cannot be undone.";
            }
            else
            {
                question = $"Permanently delete your account? Your {children.Count} child account(s) will be kept but no longer linked to a parent. This cannot be undone.";
            }

            AnsiConsole.Clear();
            Ui.Banner(Title);
            if (!InputHelper.ConfirmYesNo(question))
            {
                AnsiConsole.Clear();
                Ui.Banner(Title);
                Ui.Note("Delete cancelled.");
                InputHelper.Pause("Press Enter to continue...");
                return false;
            }

            if (!AuthService.ConfirmPassword(_parent, "CONFIRM DELETE",
                    "Enter your password to delete your account"))
            {
                AnsiConsole.Clear();
                Ui.Banner(Title);
                Ui.Note("Password not confirmed. Nothing was deleted.");
                InputHelper.Pause("Press Enter to continue...");
                return false;
            }

            AnsiConsole.Clear();
            Ui.Banner(Title);

            bool ok = true;

            if (children.Count > 0)
            {
                if (deleteChildren)
                {
                    ok = FileManager.DeleteUsers(children);
                    if (ok) FileManager.DeleteScoresOf(children.Select(c => c.Username));
                }
                else
                {
                    // Keep the children, but cut the link so a future parent with the same name cannot see them
                    foreach (Student c in children) c.UnlinkParent();
                    ok = FileManager.UpdateUsers(children);
                }
            }

            if (ok) ok = FileManager.DeleteUsers(new User[] { _parent });

            if (!ok)
            {
                Ui.Error("Something went wrong while deleting your account.");
                InputHelper.Pause("Press Enter to continue...");
                return false;
            }

            Ui.Success("Your account has been deleted. Goodbye!");
            InputHelper.Pause("Press Enter to continue...");
            return true;
        }

        // ---------- IQuizTaker ----------
        /// <summary>Guided quiz: parent selects a child and difficulty tier before running the quiz.</summary>
        public void RunQuiz()
        {
            Student child = PickChild();
            if (child == null) return;

            if (!child.IsAssigned)
            {
                ShowNotAssigned(child);
                return;
            }

            AnsiConsole.Clear();
            string tier = Ui.ChooseTier("Select difficulty tier", "Quiz Setup",
                $"[bold]GUIDED QUIZ MODE - {InputHelper.Esc(child.Username.ToUpper())} (Grade {child.GradeLevel})[/]\n[grey]Select difficulty category[/]");
            if (tier == null) return;

            new QuizSession(child.Username, child.GradeLevel, tier).Run();
        }

        /// <summary>Tells the parent that the child must be added to a class before using this feature.</summary>
        private static void ShowNotAssigned(Student child)
        {
            AnsiConsole.Clear();
            Ui.Banner("Waiting for the teacher");
            Ui.Note($"{InputHelper.Esc(child.Username)} is not in a class yet.\n[grey]Stories, vocabulary words and quizzes unlock when the teacher adds your child to the class.[/]");
            InputHelper.Pause("Press Enter to go back...");
        }

        private void ReadStoriesForChildMenu()
        {
            List<Student> children = FileManager.LoadChildren(_parent);

            if (children.Count == 0)
            {
                AnsiConsole.Clear();
                Ui.Banner("Read storybooks");
                Ui.Note("No child accounts found. Please create a child account first!");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            AnsiConsole.Clear();
            var childChoices = children.Select(c => $"{c.Username} (Grade {c.GradeLevel})").ToList();
            childChoices.Add("Back to Menu");

            int childIndex = Ui.Choose("Select a child", childChoices,
                "Read storybooks", "[bold]Whose grade level stories do you want to read?[/]");

            if (childIndex < 0 || childIndex >= children.Count) return;

            Student selectedChild = children[childIndex];

            if (!selectedChild.IsAssigned)
            {
                ShowNotAssigned(selectedChild);
                return;
            }

            int targetGrade = selectedChild.GradeLevel;

            while (true)
            {
                AnsiConsole.Clear();

                string tier = Ui.ChooseTier("Select difficulty tier to read",
                    "Parent story reader",
                    $"[bold]GRADE {targetGrade} - {InputHelper.Esc(selectedChild.Username)}[/]");

                if (tier == null) break;

                List<Story> stories = FileManager.LoadStories()
                    .Where(s => s.GradeLevel == targetGrade &&
                                s.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (stories.Count == 0)
                {
                    AnsiConsole.Clear();
                    Ui.Banner($"{tier} stories (Grade {targetGrade})");
                    Ui.Note($"No {tier.ToLower()} stories found for Grade {targetGrade} yet.");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                var storyChoices = stories.Select(s => s.Title).ToList();
                storyChoices.Add("Back");

                AnsiConsole.Clear();
                int storyIndex = Ui.Choose("Select a story to read aloud", storyChoices,
                    $"{tier} stories", $"[bold]GRADE {targetGrade}[/]");

                if (storyIndex < 0 || storyIndex >= stories.Count) continue;

                Story chosenStory = stories[storyIndex];
                AnsiConsole.Clear();
                Ui.Banner(chosenStory.Title, $"Grade {chosenStory.GradeLevel} - {chosenStory.Difficulty} Tier");
                Ui.TextBox("Story", chosenStory.Content);
                InputHelper.Pause("Press Enter to continue...");
            }
        }

        public void ViewHistory()
        {
            AnsiConsole.Clear();
            Ui.Banner("Children's progress summary");

            List<Student> children = FileManager.LoadChildren(_parent);
            if (children.Count == 0)
            {
                Ui.Note("No children added yet. Choose 'Add a Child's Account' first.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            List<ScoreRecord> allScores = FileManager.LoadScores();

            var table = Ui.NewTable("Child", "Quizzes", "Best Score", "Overall Progress");

            foreach (Student child in children.OrderBy(c => c.Username))
            {
                List<ScoreRecord> mine = allScores
                    .Where(r => r.StudentName.Equals(child.Username, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (mine.Count == 0)
                {
                    table.AddRow(InputHelper.Esc(child.Username), "0", "-", "-");
                }
                else
                {
                    double best = mine.Max(r => r.Percentage);
                    int totalSum = mine.Sum(r => r.Total);
                    double overall = totalSum > 0 ? (double)mine.Sum(r => r.Score) / totalSum * 100 : 0;

                    table.AddRow(
                        InputHelper.Esc(child.Username),
                        mine.Count.ToString(),
                        $"{best:0}%",
                        $"{overall:0}%"
                    );
                }
            }

            Ui.ShowTable(table);

            // If you also have a detailed individual history view or sub-table showing difficulty tiers per student,
            // you can apply the color coding like this:
            /*
            foreach (ScoreRecord r in ordered)
            {
                string diffColor = r.Difficulty.Equals("Easy", StringComparison.OrdinalIgnoreCase) ? "green"
                                 : r.Difficulty.Equals("Medium", StringComparison.OrdinalIgnoreCase) ? "deepskyblue1"
                                 : "red";

                string formattedDifficulty = $"[{diffColor}]{r.Difficulty}[/]";
                // Pass formattedDifficulty into your AddRow method
            }
            */

            ChartHelper.ShowFamilyChart("Overall Progress by Child",
                children.OrderBy(c => c.Username).Select(child =>
                {
                    var mine = allScores
                        .Where(r => r.StudentName.Equals(child.Username, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    int totalSum = mine.Sum(r => r.Total);
                    double? overall = mine.Count == 0 || totalSum == 0
                        ? (double?)null
                        : (double)mine.Sum(r => r.Score) / totalSum * 100;

                    return (child.Username, overall);
                }).ToList());

            // Optional export feature per student progress view
            if (children.Count == 1)
            {
                if (InputHelper.ConfirmYesNo("Do you want to export this student's progress report to a .txt file?"))
                {
                    string exportedPath = ReportExporter.ExportStudentReport(children[0].Username, children[0].GradeLevel);
                    if (!string.IsNullOrEmpty(exportedPath))
                        Ui.Success($"Report successfully saved to:\n{InputHelper.Esc(exportedPath)}");
                }
            }
            else
            {
                if (InputHelper.ConfirmYesNo("Do you want to export a specific child's progress report?"))
                {
                    Student targetChild = PickChild();
                    if (targetChild != null)
                    {
                        string exportedPath = ReportExporter.ExportStudentReport(targetChild.Username, targetChild.GradeLevel);
                        if (!string.IsNullOrEmpty(exportedPath))
                            Ui.Success($"Report successfully saved to:\n{InputHelper.Esc(exportedPath)}");
                    }
                }
            }

            InputHelper.Pause("Press Enter to continue...");
        }

        // ---------- helpers ----------
        /// <summary>Returns the chosen child, or null if there is none or the parent goes back.</summary>
        private Student PickChild()
        {
            List<Student> children = FileManager.LoadChildren(_parent);

            if (children.Count == 0)
            {
                AnsiConsole.Clear();
                Ui.Banner("Select a child");
                Ui.Note("No child accounts found. Choose 'Add a Child's Account' first.");
                InputHelper.Pause("Press Enter to continue...");
                return null;
            }

            if (children.Count == 1) return children[0]; // only one child: no need to ask

            AnsiConsole.Clear();

            var labels = children.Select(c => $"{c.Username} (Grade {c.GradeLevel})").ToList();
            labels.Add("Back");

            int index = Ui.Choose("Select a child", labels, "Select a child", "[bold]Who is this for?[/]");
            return index >= 0 && index < children.Count ? children[index] : null;
        }
    }
}