using System;
using System.Collections.Generic;
using System.Linq;
using Spectre.Console;

namespace StorybookSpellingApp
{
    /// <summary>Teacher/Admin menu: manage vocabulary, review scores, class roster, and reading stories with strict grade isolation.</summary>
    public class TeacherPortal : Portal, IVocabularyManager, IReportViewer
    {
        private readonly Teacher _teacher;

        public TeacherPortal(Teacher teacher) : base(teacher)
        {
            _teacher = teacher;
        }

        public override void ShowMenu()
        {
            string[] items =
            {
                "Add New Storybook Word & Definition",
                "View All Vocabulary Words",
                "Edit a Vocabulary Word",
                "Delete a Vocabulary Word",
                "View All Quiz Score Logs",
                "View Student Progress Summary",
                $"My Classes (Create / Manage) - Grade {_teacher.GradeLevel}",
                "Manage Reading Stories (Categorical)",
                "Export Reports (Tier/Class Reports)",
                "Delete My Account",
                "Logout"
            };

            bool logout = false;
            while (!logout)
            {
                AnsiConsole.Clear();

                int pick = MenuBox.Show("Choose an action", items, null,
                    $"Logged in as: {InputHelper.Esc(_teacher.Username)}",
                    $"[bold]TEACHER / ADMIN PORTAL - GRADE {_teacher.GradeLevel}[/]");

                switch (pick)
                {
                    case 0: AddWord(); break;
                    case 1: ViewWords(); break;
                    case 2: EditWord(); break;
                    case 3: DeleteWord(); break;
                    case 4: ViewAllScores(); break;
                    case 5: ViewProgressSummary(); break;
                    case 6: ManageMyClass(); break;
                    case 7: ManageStoriesMenu(); break;
                    case 8: ExportReportsMenu(); break;
                    case 9: if (DeleteMyAccount()) logout = true; break;
                    default: AnsiConsole.Clear(); logout = true; break;
                }
            }
        }

        // ==========================================
        // VOCABULARY MANAGEMENT (IVocabularyManager)
        // ==========================================

        public void AddWord()
        {
            const string Title = "Add new storybook word";

            while (true)
            {
                string word = Ui.Ask(Title, "Story / word", "2-30 letters only", maxLength: 30);
                if (InputHelper.IsBack(word)) return;

                if (!InputHelper.IsValidWord(word))
                {
                    AnsiConsole.Clear();
                    Ui.Banner(Title);
                    InputHelper.ShowError("A word must be 2-30 letters only.");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                int gradeLevel = _teacher.GradeLevel;
                List<VocabularyWord> words = FileManager.LoadVocabulary();

                bool duplicate = words.Any(w => w.GradeLevel == gradeLevel &&
                                               w.Word.Equals(word, StringComparison.OrdinalIgnoreCase));
                if (duplicate)
                {
                    AnsiConsole.Clear();
                    Ui.Banner(Title);
                    InputHelper.ShowError($"'{word.ToUpper()}' already exists for Grade {gradeLevel}.");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                string definition = Ui.Ask(Title, "Definition or story clue",
                    "Up to 200 characters, no | symbol",
                    context: $"Word: [bold]{InputHelper.Esc(word)}[/]",
                    maxLength: 200);
                if (InputHelper.IsBack(definition)) return;

                if (!InputHelper.IsValidDefinition(definition))
                {
                    AnsiConsole.Clear();
                    Ui.Banner(Title);
                    InputHelper.ShowError("Definition cannot be over 200 characters or contain the '|' symbol.");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                AnsiConsole.Clear();
                string difficulty = Ui.ChooseTier("Select difficulty level", Title,
                    $"Word: [bold]{InputHelper.Esc(word)}[/]\n[grey]{InputHelper.Esc(definition)}[/]");

                if (difficulty == null) return;

                VocabularyWord newItem = new VocabularyWord(word, definition, gradeLevel, difficulty);
                words.Add(newItem);

                AnsiConsole.Clear();
                Ui.Banner(Title);
                if (FileManager.SaveVocabulary(words))
                {
                    Ui.Success($"Word '{InputHelper.Esc(word)}' added successfully for Grade {gradeLevel} ({difficulty} tier)!");
                }
                else
                {
                    Ui.Error("Failed to save word.");
                }

                AnsiConsole.WriteLine();
                if (!InputHelper.ConfirmYesNo("Add another word?"))
                {
                    break;
                }
            }
        }

        public void ViewWords()
        {
            AnsiConsole.Clear();
            List<VocabularyWord> words = FileManager.LoadVocabulary()
                .Where(w => w.GradeLevel == _teacher.GradeLevel)
                .ToList();

            int easyCount = words.Count(w => w.Difficulty.Equals("Easy", StringComparison.OrdinalIgnoreCase));
            int medCount = words.Count(w => w.Difficulty.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int diffCount = words.Count(w => w.Difficulty.Equals("Difficult", StringComparison.OrdinalIgnoreCase));

            Ui.Banner($"Current storybook vocabulary list (Grade {_teacher.GradeLevel})",
                $"Easy: {easyCount} | Medium: {medCount} | Difficult: {diffCount}");

            var sortedWords = words.OrderBy(w => Array.IndexOf(VocabularyWord.Tiers, w.Difficulty)).ToList();

            PrintWords(sortedWords);

            ChartHelper.ShowTierBreakdown("Words per Difficulty Tier", easyCount, medCount, diffCount);
            InputHelper.Pause("Press Enter to continue...");
        }

        private static void PrintWords(List<VocabularyWord> words)
        {
            if (words.Count == 0)
            {
                Ui.Note("No words found in the system for this grade.");
                AnsiConsole.WriteLine();
                return;
            }

            // NewTable automatically cycles through distinct bright colors for each column header
            var table = Ui.NewTable("No.", "Word", "Hint / Definition", "Difficulty", "Date Added");

            for (int i = 0; i < words.Count; i++)
            {
                table.AddRow(
                    (i + 1).ToString(),
                    InputHelper.Esc(words[i].Word),
                    InputHelper.Esc(words[i].Definition),
                    Ui.TierMarkup(words[i].Difficulty),
                    words[i].DateAdded.ToString("yyyy-MM-dd"));
            }

            Ui.ShowTable(table);
        }

        /// <summary>Asks for a word number below the table. Returns the 0-based index, or -1 to cancel.</summary>
        private static int PickWordIndex(List<VocabularyWord> words, string action)
        {
            string message = null;
            while (true)
            {
                string input = Ui.Ask($"Select a word to {action}", "Word number",
                    $"Enter 1 to {words.Count}. Type 0 or B to cancel.",
                    message, maxLength: 6, clear: false);

                if (InputHelper.IsBack(input)) return -1;

                if (int.TryParse(input, out int number) && number >= 0 && number <= words.Count)
                {
                    return number == 0 ? -1 : number - 1;
                }

                message = $"Invalid number. Please enter 0 to {words.Count}.";
            }
        }

        public void EditWord()
        {
            AnsiConsole.Clear();
            Ui.Banner("Edit a vocabulary word");

            List<VocabularyWord> words = FileManager.LoadVocabulary();
            List<VocabularyWord> gradeWords = words.Where(w => w.GradeLevel == _teacher.GradeLevel).ToList();

            if (gradeWords.Count == 0)
            {
                Ui.Note("No words to edit for this grade.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            PrintWords(gradeWords);
            int index = PickWordIndex(gradeWords, "edit");
            if (index < 0) return;

            VocabularyWord target = gradeWords[index];
            string current = $"Editing: [bold]{InputHelper.Esc(target.Word)}[/] - {InputHelper.Esc(target.Definition)}";

            string newWord = Ui.Ask("Edit a vocabulary word", "New word",
                "Press Enter to keep the current word",
                context: current, maxLength: 30, allowEmpty: true);
            if (InputHelper.IsBack(newWord)) return;
            if (string.IsNullOrEmpty(newWord)) newWord = target.Word;

            if (!InputHelper.IsValidWord(newWord))
            {
                AnsiConsole.Clear();
                InputHelper.ShowError("A word must be 2-30 letters only.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }
            bool duplicate = gradeWords.Any(w => !ReferenceEquals(w, target) &&
                                           w.Word.Equals(newWord, StringComparison.OrdinalIgnoreCase));
            if (duplicate)
            {
                AnsiConsole.Clear();
                InputHelper.ShowError($"'{newWord.ToUpper()}' already exists in this grade's list.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            string newDef = Ui.Ask("Edit a vocabulary word", "New definition",
                "Press Enter to keep the current definition",
                context: current + $"\nNew word: [bold]{InputHelper.Esc(newWord)}[/]",
                maxLength: 200, allowEmpty: true);
            if (InputHelper.IsBack(newDef)) return;
            if (string.IsNullOrEmpty(newDef)) newDef = target.Definition;

            if (!InputHelper.IsValidDefinition(newDef))
            {
                AnsiConsole.Clear();
                InputHelper.ShowError("Definition cannot be over 200 characters or contain the '|' symbol.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            AnsiConsole.Clear();
            string[] diffItems = { $"Keep current ({target.Difficulty})", "Easy", "Medium", "Difficult" };
            int diffPick = Ui.Choose("Select difficulty", diffItems, "Edit a vocabulary word",
                $"Current difficulty: [bold]{InputHelper.Esc(target.Difficulty)}[/]");
            string newDiff = diffPick == 0 ? target.Difficulty : diffItems[diffPick];

            target.Update(newWord, newDef, newDiff);
            AnsiConsole.Clear();
            Ui.Banner("Edit a vocabulary word");
            if (FileManager.SaveVocabulary(words))
            {
                Ui.Success("Word updated successfully!");
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        public void DeleteWord()
        {
            AnsiConsole.Clear();
            Ui.Banner("Delete a vocabulary word");

            List<VocabularyWord> words = FileManager.LoadVocabulary();
            List<VocabularyWord> gradeWords = words.Where(w => w.GradeLevel == _teacher.GradeLevel).ToList();

            if (gradeWords.Count == 0)
            {
                Ui.Note("No words to delete for this grade.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            PrintWords(gradeWords);
            int index = PickWordIndex(gradeWords, "delete");
            if (index < 0) return;

            VocabularyWord target = gradeWords[index];
            AnsiConsole.Clear();
            Ui.Banner("Delete a vocabulary word");
            if (InputHelper.ConfirmYesNo($"Really delete '{target.Word}'?"))
            {
                string removed = target.Word;
                words.Remove(target);
                AnsiConsole.Clear();
                Ui.Banner("Delete a vocabulary word");
                if (FileManager.SaveVocabulary(words))
                {
                    Ui.Success($"'{InputHelper.Esc(removed)}' was deleted.");
                }
            }
            else
            {
                AnsiConsole.Clear();
                Ui.Banner("Delete a vocabulary word");
                Ui.Note("Delete cancelled.");
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        // ==========================================
        // REPORTS (IReportViewer) & TIER/CLASS REPORTS
        // ==========================================
        public void ViewAllScores()
        {
            AnsiConsole.Clear();
            Ui.Banner($"Quiz score logs (Grade {_teacher.GradeLevel})");

            List<ScoreRecord> records = FileManager.LoadScores();
            var gradeStudentNames = FileManager.LoadStudentsOfTeacher(_teacher.Username)
                .Select(s => s.Username)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var gradeRecords = records.Where(r => gradeStudentNames.Contains(r.StudentName)).ToList();

            if (gradeRecords.Count == 0)
            {
                Ui.Note("No quiz history recorded yet for your class.");
            }
            else
            {
                var table = Ui.NewTable("Date & Time", "Student", "Tier", "Score", "Needed Hint", "Missed", "Percent");

                foreach (ScoreRecord r in gradeRecords.OrderBy(x => x.Timestamp))
                {
                    table.AddRow(
                        r.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                        InputHelper.Esc(r.StudentName),
                        Ui.TierMarkup(r.Difficulty),
                        $"{r.Score}/{r.Total}",
                        r.NeededHint.ToString(),
                        r.MissedAfterHint.ToString(),
                        $"{r.Percentage:0}%");
                }

                Ui.ShowTable(table);
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        public void ViewProgressSummary()
        {
            AnsiConsole.Clear();
            Ui.Banner($"Student progress summary (Grade {_teacher.GradeLevel})");

            List<ScoreRecord> records = FileManager.LoadScores();
            var gradeStudentNames = FileManager.LoadStudentsOfTeacher(_teacher.Username)
             .Select(s => s.Username)
             .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var gradeRecords = records.Where(r => gradeStudentNames.Contains(r.StudentName)).ToList();

            if (gradeRecords.Count == 0)
            {
                Ui.Note("No quiz history recorded yet for your class.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            var table = Ui.NewTable("Student", "Quizzes", "Best Score", "Overall Progress");

            foreach (var group in gradeRecords.GroupBy(r => r.StudentName).OrderBy(g => g.Key))
            {
                int quizzes = group.Count();
                double best = group.Max(r => r.Percentage);
                double overall = (double)group.Sum(r => r.Score) / group.Sum(r => r.Total) * 100;

                table.AddRow(
                    InputHelper.Esc(group.Key),
                    quizzes.ToString(),
                    $"{best:0}%",
                    $"{overall:0}%");
            }

            Ui.ShowTable(table);

            ChartHelper.ShowClassChart("Overall Progress by Student",
                gradeRecords.GroupBy(r => r.StudentName)
                    .Select(g => (g.Key, (double)g.Sum(r => r.Score) / g.Sum(r => r.Total) * 100))
                    .ToList());

            if (InputHelper.ConfirmYesNo("View a student's detailed quiz history?"))
            {
                ShowStudentHistory(gradeRecords);
            }
        }

        /// <summary>Lets the teacher pick a student and see that student's quiz table and chart.</summary>
        private void ShowStudentHistory(List<ScoreRecord> gradeRecords)
        {
            var names = gradeRecords
                .Select(r => r.StudentName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n)
                .ToList();

            while (true)
            {
                AnsiConsole.Clear();

                var choices = new List<string>(names);
                choices.Add("Back");

                int pick = Ui.Choose("Select a student", choices,
                    "Quiz history", $"[bold]GRADE {_teacher.GradeLevel}[/]");

                if (pick < 0 || pick >= names.Count) return;
                string picked = names[pick];

                var mine = gradeRecords
                    .Where(r => r.StudentName.Equals(picked, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.Timestamp)
                    .ToList();

                AnsiConsole.Clear();
                Ui.Banner($"Quiz history for {picked}");

                var table = Ui.NewTable("Date & Time", "Tier", "Score", "Percent");

                foreach (ScoreRecord r in mine)
                {
                    table.AddRow(
                        r.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                        r.Difficulty,
                        $"{r.Score}/{r.Total}",
                        $"{r.Percentage:0}%");
                }

                Ui.ShowTable(table);

                // Chart of the 5 most recent quizzes, numbered by their place in the full history
                int start = System.Math.Max(0, mine.Count - 5);
                var last5 = mine.Skip(start).ToList();

                ChartHelper.ShowProgressChart(
                    $"Last {last5.Count} Quiz{(last5.Count == 1 ? "" : "zes")}",
                    last5.Select((r, i) => ($"Quiz {start + i + 1} - {r.Difficulty}", r.Percentage)).ToList());

                InputHelper.Pause("Press Enter to choose another student...");
            }
        }


        // ==========================================
        // EXPORT REPORTS (with per-class selection)
        // ==========================================

        /// <summary>
        /// Asks which class to export when the teacher has more than one.
        /// Returns false if the teacher chose Back. cls is null for "All classes".
        /// With 0 classes there is nothing to choose; with 1 class it is selected automatically.
        /// </summary>
        private bool ChooseExportClass(out SchoolClass cls)
        {
            cls = null;

            List<SchoolClass> classes = FileManager.LoadClasses()
                .Where(c => c.TeacherUsername.Equals(_teacher.Username, StringComparison.OrdinalIgnoreCase))
                .OrderBy(c => c.ClassName)
                .ToList();

            if (classes.Count == 0) return true;                     // nothing to pick
            if (classes.Count == 1) { cls = classes[0]; return true; }

            var labels = classes
                .Select(c => $"{c.ClassName} ({GetRoster(c).Count} students)")
                .ToList();
            labels.Add("All My Classes (combined)");
            labels.Add("Back");

            AnsiConsole.Clear();
            int pick = Ui.Choose("Which class do you want to export?", labels,
                "Export reports", $"[bold]GRADE {_teacher.GradeLevel}[/]");

            if (pick < 0 || pick == labels.Count - 1) return false;  // Back
            if (pick < classes.Count) cls = classes[pick];           // otherwise "All" -> cls stays null
            return true;
        }

        private void ExportReportsMenu()
        {
            string[] items =
            {
                "Export Complete Class Report",
                "Export Report by Difficulty Tier (Easy / Medium / Difficult)",
                "Back"
            };

            while (true)
            {
                AnsiConsole.Clear();

                int pick = Ui.Choose("Select report export option", items,
                    "Export reports", $"[bold]GRADE {_teacher.GradeLevel}[/]");

                if (pick == 0)
                {
                    if (!ChooseExportClass(out SchoolClass cls)) continue;

                    string exportedPath = ReportExporter.ExportClassReport(_teacher.GradeLevel, _teacher.Username, cls);
                    if (!string.IsNullOrEmpty(exportedPath))
                    {
                        AnsiConsole.Clear();
                        Ui.Banner("Export reports");
                        string what = cls == null ? "Complete class report" : $"Class report for {InputHelper.Esc(cls.ClassName)}";
                        Ui.Success($"{what} successfully saved to:\n{InputHelper.Esc(exportedPath)}");
                        InputHelper.Pause("Press Enter to continue...");
                    }
                }
                else if (pick == 1)
                {
                    if (!ChooseExportClass(out SchoolClass cls)) continue;

                    AnsiConsole.Clear();
                    string tier = Ui.ChooseTier("Select difficulty tier to export", "Export reports",
                        $"[bold]GRADE {_teacher.GradeLevel}[/]");

                    if (tier == null) continue;

                    string exportedPath = ReportExporter.ExportTierReport(_teacher.GradeLevel, tier, _teacher.Username, cls);
                    if (!string.IsNullOrEmpty(exportedPath))
                    {
                        AnsiConsole.Clear();
                        Ui.Banner("Export reports");
                        string what = cls == null ? $"{InputHelper.Esc(tier)} tier report" : $"{InputHelper.Esc(tier)} tier report for {InputHelper.Esc(cls.ClassName)}";
                        Ui.Success($"{what} successfully saved to:\n{InputHelper.Esc(exportedPath)}");
                        InputHelper.Pause("Press Enter to continue...");
                    }
                }
                else
                {
                    break;
                }
            }
        }

        // ==========================================
        // DELETE MY ACCOUNT
        // ==========================================
        /// <summary>
        /// Permanently deletes this teacher's account and classes.
        /// Their students become unassigned (accounts and quiz history are kept).
        /// Returns true if the account was deleted (the caller then logs out).
        /// </summary>
        private bool DeleteMyAccount()
        {
            const string Title = "Delete my account";

            List<SchoolClass> myClasses = FileManager.LoadClasses()
                .Where(c => c.TeacherUsername.Equals(_teacher.Username, StringComparison.OrdinalIgnoreCase))
                .ToList();
            List<Student> myStudents = FileManager.LoadStudentsOfTeacher(_teacher.Username);

            AnsiConsole.Clear();
            Ui.Banner(Title);
            Ui.Note($"This will permanently delete the teacher account '{InputHelper.Esc(_teacher.Username)}'.\n" +
                    $"- {myClasses.Count} class(es) will be deleted.\n" +
                    $"- {myStudents.Count} student(s) will become unassigned (their accounts and quiz history are kept).\n" +
                    "[grey]Vocabulary words and stories are shared by grade, so they are not deleted.[/]");

            if (!InputHelper.ConfirmYesNo("Do you really want to delete your account? This cannot be undone."))
            {
                AnsiConsole.Clear();
                Ui.Banner(Title);
                Ui.Note("Delete cancelled.");
                InputHelper.Pause("Press Enter to continue...");
                return false;
            }

            if (!AuthService.ConfirmPassword(_teacher, "CONFIRM DELETE",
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

            // 1. Unassign the students
            foreach (Student s in myStudents) s.AssignTeacher("Unassigned", "");
            bool ok = myStudents.Count == 0 || FileManager.UpdateUsers(myStudents);

            // 2. Remove the teacher's classes
            if (ok)
            {
                List<SchoolClass> all = FileManager.LoadClasses();
                all.RemoveAll(c => c.TeacherUsername.Equals(_teacher.Username, StringComparison.OrdinalIgnoreCase));
                ok = FileManager.SaveClasses(all);
            }

            // 3. Remove the account itself (last, so a failure above never leaves classes without a teacher)
            if (ok) ok = FileManager.DeleteUsers(new User[] { _teacher });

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

        // ==========================================
        // MY CLASS (CREATE, ENROLL, REMOVE)
        // ==========================================
        private List<Student> GetRoster(SchoolClass cls)
        {
            return FileManager.LoadUsers().OfType<Student>()
                .Where(s => s.GradeLevel == _teacher.GradeLevel &&
                            s.TeacherName.Trim().Equals(_teacher.Username.Trim(), StringComparison.OrdinalIgnoreCase) &&
                            s.ClassCode.Equals(cls.JoinCode, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        private void ManageMyClass()
        {
            while (true)
            {
                AnsiConsole.Clear();

                List<SchoolClass> classes = FileManager.LoadClasses()
                    .Where(c => c.TeacherUsername.Equals(_teacher.Username, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(c => c.ClassName)
                    .ToList();

                string info = classes.Count == 0
                    ? $"[bold]MY CLASSES - GRADE {_teacher.GradeLevel}[/]\n[grey]You have no class yet.[/]"
                    : $"[bold]MY CLASSES - GRADE {_teacher.GradeLevel}[/]";

                var labels = classes
                    .Select(c => $"{c.ClassName} ({GetRoster(c).Count} students)")
                    .ToList();
                labels.Add("Create a New Class");
                labels.Add("Back");

                int pick = Ui.Choose("Select a class to manage", labels, "My classes", info);

                if (pick == labels.Count - 1) return;

                if (pick == labels.Count - 2)
                {
                    CreateClass();
                    continue;
                }

                if (pick >= 0 && pick < classes.Count) ManageOneClass(classes[pick]);
            }
        }

        private void ManageOneClass(SchoolClass cls)
        {
            string[] items =
            {
                "View Class Roster",
                "Add a Student to My Class",
                "Add All Unassigned Students",
                "Remove a Student from My Class",
                "Delete This Class",
                "Back"
            };

            while (true)
            {
                AnsiConsole.Clear();
                List<Student> roster = GetRoster(cls);

                int pick = Ui.Choose("What would you like to do?", items,
                    $"My class: {cls.ClassName}",
                    $"[bold]GRADE {cls.GradeLevel}[/]\n[grey]Students enrolled: {roster.Count}[/]");

                if (pick == 0) ViewRoster(roster);
                else if (pick == 1) AddStudentToClass(cls);
                else if (pick == 2) AddAllStudents(cls);
                else if (pick == 3) RemoveFromClass(roster);
                else if (pick == 4)
                {
                    DeleteClass(cls);
                    return; // Return to the main classes list after deletion
                }
                else return;
            }
        }

        private void DeleteClass(SchoolClass cls)
        {
            AnsiConsole.Clear();
            Ui.Banner("Delete class");

            List<Student> roster = GetRoster(cls);

            string warning = roster.Count > 0
                ? $"Warning: '{cls.ClassName}' has {roster.Count} student(s) enrolled.\nDeleting this class will remove the class and unassign its students."
                : $"Are you sure you want to delete class '{cls.ClassName}'?";

            if (!InputHelper.ConfirmYesNo(warning))
            {
                Ui.Note("Class deletion cancelled.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            // Load all classes and remove the target class by its join code
            List<SchoolClass> classes = FileManager.LoadClasses();
            classes.RemoveAll(c => c.JoinCode.Equals(cls.JoinCode, StringComparison.OrdinalIgnoreCase));

            if (!FileManager.SaveClasses(classes))
            {
                Ui.Error("Failed to update classes file.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            // Unassign students who were in this class
            if (roster.Count > 0)
            {
                foreach (Student s in roster)
                {
                    s.AssignTeacher("Unassigned", "");
                }
                FileManager.UpdateUsers(roster);
            }

            Ui.Success($"Class '{InputHelper.Esc(cls.ClassName)}' has been successfully deleted!");
            InputHelper.Pause("Press Enter to continue...");
        }

        private void CreateClass()
        {
            string title = $"Create a class - Grade {_teacher.GradeLevel}";

            string name = Ui.Ask(title, "Class name", "e.g. Sunflower. Type B to cancel.", maxLength: 30);
            if (InputHelper.IsBack(name)) return;

            if (!SchoolClass.IsValidName(name))
            {
                AnsiConsole.Clear();
                Ui.Banner(title);
                InputHelper.ShowError("Class name must be 1-30 characters and cannot contain '|'.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            List<SchoolClass> all = FileManager.LoadClasses();
            if (all.Any(c => c.GradeLevel == _teacher.GradeLevel &&
                             c.ClassName.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                AnsiConsole.Clear();
                Ui.Banner(title);
                InputHelper.ShowError("A class with that name already exists for this grade.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            bool firstClass = !all.Any(c => c.TeacherUsername.Equals(_teacher.Username, StringComparison.OrdinalIgnoreCase));

            string code = SchoolClass.GenerateCode(_teacher.GradeLevel, all.Select(c => c.JoinCode));
            SchoolClass cls = new SchoolClass(name, _teacher.Username, _teacher.GradeLevel, code);

            AnsiConsole.Clear();
            Ui.Banner(title);

            if (!FileManager.SaveClass(cls))
            {
                Ui.Error("Failed to save the class.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            // Students assigned to this teacher before classes existed go into her first class
            if (firstClass)
            {
                var legacy = FileManager.LoadUsers().OfType<Student>()
                    .Where(s => s.GradeLevel == _teacher.GradeLevel &&
                                s.TeacherName.Trim().Equals(_teacher.Username.Trim(), StringComparison.OrdinalIgnoreCase) &&
                                string.IsNullOrEmpty(s.ClassCode))
                    .ToList();

                foreach (Student s in legacy) s.AssignTeacher(_teacher.Username, code);
                if (legacy.Count > 0) FileManager.UpdateUsers(legacy);
            }

            Ui.Success($"Class '{InputHelper.Esc(name)}' (Grade {_teacher.GradeLevel}) created!");
            InputHelper.Pause("Press Enter to continue...");
        }

        private void ViewRoster(List<Student> roster)
        {
            AnsiConsole.Clear();
            Ui.Banner("Class roster");

            if (roster.Count == 0)
            {
                Ui.Note("No students enrolled yet.");
            }
            else
            {
                var table = Ui.NewTable("Student", "Grade", "Parent");

                foreach (Student s in roster.OrderBy(x => x.Username))
                {
                    table.AddRow(
                        InputHelper.Esc(s.Username),
                        s.GradeLevel.ToString(),
                        s.ParentName.Length > 0 ? InputHelper.Esc(s.ParentName) : "[grey]not linked[/]");
                }
                Ui.ShowTable(table);
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        private void AddStudentToClass(SchoolClass cls)
        {
            var unassigned = FileManager.LoadUsers().OfType<Student>()
                .Where(s => s.GradeLevel == _teacher.GradeLevel &&
                            (string.IsNullOrWhiteSpace(s.TeacherName) ||
                             s.TeacherName.Equals("Unassigned", StringComparison.OrdinalIgnoreCase)))
                .OrderBy(s => s.Username)
                .ToList();

            AnsiConsole.Clear();

            if (unassigned.Count == 0)
            {
                Ui.Banner("Add a student to my class");
                Ui.Note($"No unassigned Grade {_teacher.GradeLevel} students are available.\n[grey]Students must be registered by their parents first.[/]");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            var labels = unassigned
                .Select(s => s.ParentName.Length > 0
                    ? $"{s.Username} (Parent: {s.ParentName})"
                    : s.Username)
                .ToList();
            labels.Add("Back");

            int index = Ui.Choose($"Select a Grade {_teacher.GradeLevel} student", labels,
                "Add a student to my class", $"[bold]{InputHelper.Esc(cls.ClassName)}[/]");

            if (index < 0 || index >= unassigned.Count) return;

            Student target = unassigned[index];
            target.AssignTeacher(_teacher.Username, cls.JoinCode);

            AnsiConsole.Clear();
            Ui.Banner("Add a student to my class");
            if (FileManager.UpdateUser(target))
                Ui.Success($"{InputHelper.Esc(target.Username)} added to {InputHelper.Esc(cls.ClassName)}!");
            else
                Ui.Error("Failed to save the change.");

            InputHelper.Pause("Press Enter to continue...");
        }

        private void AddAllStudents(SchoolClass cls)
        {
            AnsiConsole.Clear();
            Ui.Banner($"Add all students - Grade {_teacher.GradeLevel}");

            var unassigned = FileManager.LoadUsers().OfType<Student>()
                .Where(s => s.GradeLevel == _teacher.GradeLevel && !s.IsAssigned)
                .OrderBy(s => s.Username)
                .ToList();

            if (unassigned.Count == 0)
            {
                Ui.Note($"No unassigned Grade {_teacher.GradeLevel} students are available.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            var table = Ui.NewTable("Student", "Parent");

            foreach (Student s in unassigned)
            {
                table.AddRow(
                    InputHelper.Esc(s.Username),
                    s.ParentName.Length > 0 ? InputHelper.Esc(s.ParentName) : "[grey]-[/]");
            }

            Ui.ShowTable(table);

            if (!InputHelper.ConfirmYesNo($"Add all {unassigned.Count} students to '{cls.ClassName}'?"))
            {
                AnsiConsole.Clear();
                Ui.Banner($"Add all students - Grade {_teacher.GradeLevel}");
                Ui.Note("Cancelled. No students were added.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            foreach (Student s in unassigned)
            {
                s.AssignTeacher(_teacher.Username, cls.JoinCode);
            }

            AnsiConsole.Clear();
            Ui.Banner($"Add all students - Grade {_teacher.GradeLevel}");
            if (FileManager.UpdateUsers(unassigned))
                Ui.Success($"{unassigned.Count} students added to {InputHelper.Esc(cls.ClassName)}!");
            else
                Ui.Error("Failed to save the changes.");

            InputHelper.Pause("Press Enter to continue...");
        }

        private void RemoveFromClass(List<Student> roster)
        {
            AnsiConsole.Clear();

            if (roster.Count == 0)
            {
                Ui.Banner("Remove a student");
                Ui.Note("You have no students in your class to remove.");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            var labels = roster.Select(s => s.Username).ToList();
            labels.Add("Back");

            int index = Ui.Choose("Select a student to remove", labels,
                "Remove a student", $"[bold]GRADE {_teacher.GradeLevel}[/]");

            if (index < 0 || index >= roster.Count) return;

            Student target = roster[index];

            AnsiConsole.Clear();
            Ui.Banner("Remove a student");
            if (InputHelper.ConfirmYesNo($"Remove '{target.Username}' from your class? (Their account and quiz history are kept)"))
            {
                target.AssignTeacher("Unassigned", "");
                AnsiConsole.Clear();
                Ui.Banner("Remove a student");
                if (FileManager.UpdateUser(target))
                    Ui.Success($"{InputHelper.Esc(target.Username)} removed from your class.");
                else
                    Ui.Error("Failed to update the student record.");
            }
            else
            {
                AnsiConsole.Clear();
                Ui.Banner("Remove a student");
                Ui.Note("Removal cancelled.");
            }
            InputHelper.Pause("Press Enter to continue...");
        }

        // ==========================================
        // STORY MANAGEMENT (CATEGORICAL)
        // ==========================================
        private void ManageStoriesMenu()
        {
            string[] items =
            {
                "View Stories by Difficulty",
                "Add New Story by Difficulty",
                "Back"
            };

            while (true)
            {
                AnsiConsole.Clear();

                int pick = Ui.Choose("Choose a story action", items,
                    "Story management", $"[bold]GRADE {_teacher.GradeLevel}[/]");

                if (pick == 0) ViewStoriesCategorical();
                else if (pick == 1) AddStoryCategorical();
                else break;
            }
        }

        private void ViewStoriesCategorical()
        {
            List<Story> allStories = FileManager.LoadStories()
                .Where(s => s.GradeLevel == _teacher.GradeLevel)
                .ToList();

            int easyCount = allStories.Count(s => s.Difficulty.Equals("Easy", StringComparison.OrdinalIgnoreCase));
            int medCount = allStories.Count(s => s.Difficulty.Equals("Medium", StringComparison.OrdinalIgnoreCase));
            int diffCount = allStories.Count(s => s.Difficulty.Equals("Difficult", StringComparison.OrdinalIgnoreCase));

            AnsiConsole.Clear();
            string tier = Ui.ChooseTier("Select difficulty tier to view stories", "View stories",
                $"[bold]GRADE {_teacher.GradeLevel}[/]\n[grey]Easy: {easyCount} | Medium: {medCount} | Difficult: {diffCount}[/]");

            if (tier == null) return;

            AnsiConsole.Clear();
            Ui.Banner($"{tier} stories (Grade {_teacher.GradeLevel})");

            List<Story> stories = allStories
                .Where(s => s.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (stories.Count == 0)
            {
                Ui.Note($"No {tier.ToLower()} stories found for Grade {_teacher.GradeLevel}.");
            }
            else
            {
                var table = Ui.NewTable("No.", "Story Title", "Preview");

                for (int i = 0; i < stories.Count; i++)
                {
                    string preview = stories[i].Content.Length > 50
                        ? stories[i].Content.Substring(0, 47) + "..."
                        : stories[i].Content;

                    table.AddRow((i + 1).ToString(), InputHelper.Esc(stories[i].Title), InputHelper.Esc(preview));
                }

                Ui.ShowTable(table);
            }

            InputHelper.Pause("Press Enter to continue...");
        }

        private void AddStoryCategorical()
        {
            while (true)
            {
                AnsiConsole.Clear();
                string tier = Ui.ChooseTier("Select difficulty tier for the new story", "Add new story",
                    $"[bold]GRADE {_teacher.GradeLevel}[/]");

                if (tier == null) return;

                string heading = $"Add {tier.ToLower()} story";

                string title = Ui.Ask(heading, "Story title", "Up to 100 characters, no | symbol",
                    context: $"[grey]Grade {_teacher.GradeLevel} - {tier} tier[/]", maxLength: 100);
                if (InputHelper.IsBack(title) || string.IsNullOrWhiteSpace(title)) return;

                if (title.Contains("|"))
                {
                    AnsiConsole.Clear();
                    Ui.Banner(heading);
                    InputHelper.ShowError("Story title cannot contain the '|' symbol.");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                List<Story> existingStories = FileManager.LoadStories();
                if (existingStories.Any(s => s.GradeLevel == _teacher.GradeLevel &&
                                           s.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase) &&
                                           s.Title.Equals(title, StringComparison.OrdinalIgnoreCase)))
                {
                    AnsiConsole.Clear();
                    Ui.Banner(heading);
                    InputHelper.ShowError($"A story titled '{title}' already exists for Grade {_teacher.GradeLevel} ({tier} tier).");
                    InputHelper.Pause("Press Enter to continue...");
                    continue;
                }

                string content = Ui.Ask(heading, "Story content / passage", "Up to 5000 characters, no | symbol",
                    context: $"Title: [bold]{InputHelper.Esc(title)}[/]", maxLength: 5000);
                if (InputHelper.IsBack(content) || string.IsNullOrWhiteSpace(content)) return;

                AnsiConsole.Clear();
                Ui.Banner(heading);

                try
                {
                    Story newStory = new Story(title, content, _teacher.GradeLevel, tier);

                    if (FileManager.SaveStory(newStory))
                    {
                        Ui.Success($"Story '{InputHelper.Esc(title)}' added successfully to Grade {_teacher.GradeLevel} ({tier} tier)!");
                    }
                    else
                    {
                        Ui.Error("Failed to save story.");
                    }
                }
                catch (Exception ex)
                {
                    InputHelper.ShowError(ex.Message);
                }

                InputHelper.Pause("Press Enter to continue...");
                break;
            }
        }
    }
}