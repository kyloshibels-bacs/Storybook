using System;
using System.Collections.Generic;
using System.Linq;
using Spectre.Console;

namespace StorybookSpellingApp
{
    public class StudentPortal : Portal, IQuizTaker
    {
        private readonly Student _student;

        public StudentPortal(Student student) : base(student)
        {
            _student = student;
        }


        public override void ShowMenu()
        {
            string[] items = { "Start Spelling Quiz", "Read Storybooks (Categorical)",
                       "View Vocabulary Words", "View My Quiz History", "Logout" };

            bool logout = false;
            while (!logout)
            {
                AnsiConsole.Clear();

                int pick = MenuBox.Show("Choose an action", items, null,
                    $"Welcome, {InputHelper.Esc(_student.Username)}",
                    $"[bold]STUDENT PORTAL - GRADE {_student.GradeLevel}[/]\n{GetTeacherInfo()}");

                switch (pick)
                {
                    case 0: RunQuiz(); break;
                    case 1: if (RequireTeacher()) ReadStoriesMenu(); break;
                    case 2: if (RequireTeacher()) ViewVocabularyMenu(); break;
                    case 3: ViewHistory(); break;
                    default: AnsiConsole.Clear(); logout = true; break;
                }
            }
        }

        /// <summary>Reloads the student so a new teacher assignment shows up without logging out again.</summary>
        private string GetTeacherInfo()
        {
            Student fresh = FileManager.LoadUsers().OfType<Student>()
                .FirstOrDefault(s => s.Username.Equals(_student.Username, StringComparison.OrdinalIgnoreCase)) ?? _student;

            if (string.IsNullOrWhiteSpace(fresh.TeacherName) ||
                fresh.TeacherName.Equals("Unassigned", StringComparison.OrdinalIgnoreCase))
            {
                return "[yellow]Teacher: not assigned yet[/]";
            }

            SchoolClass cls = FileManager.FindClassByCode(fresh.ClassCode);
            string classPart = cls != null ? $" | Class: {InputHelper.Esc(cls.ClassName)}" : "";
            return $"[teal]Teacher: {InputHelper.Esc(fresh.TeacherName)}{classPart}[/]";
        }

        /// <summary>Returns true if the student has a teacher. Otherwise shows a waiting screen.</summary>
        private bool RequireTeacher()
        {
            Student fresh = FileManager.LoadUsers().OfType<Student>()
                .FirstOrDefault(s => s.Username.Equals(_student.Username, StringComparison.OrdinalIgnoreCase)) ?? _student;

            if (fresh.IsAssigned) return true;

            AnsiConsole.Clear();
            Ui.Banner("Waiting for your teacher");
            Ui.Note("You are not in a class yet.\n[grey]Stories, vocabulary words and quizzes unlock when your teacher adds you to the class.[/]");
            Ui.Pause("Press Enter to go back...");
            return false;
        }

        public void RunQuiz()
        {
            if (!RequireTeacher()) return;
            AnsiConsole.Clear();

            string tier = Ui.ChooseTier("Select difficulty tier", "Quiz Setup",
                $"[bold]SPELLING QUIZ - GRADE {_student.GradeLevel}[/]\n[grey]Select your difficulty category[/]",
                "Back to Menu");
            if (tier == null) return;

            QuizSession session = new QuizSession(_student.Username, _student.GradeLevel, tier);
            session.Run();
        }

        public void ViewHistory()
        {
            AnsiConsole.Clear();
            Ui.Banner($"Quiz history for {_student.Username}");

            List<ScoreRecord> records = FileManager.LoadScores(_student.Username);

            if (records.Count == 0)
            {
                Ui.Note("You haven't completed any spelling quizzes yet. Try taking one!");
            }
            else
            {
                var ordered = records.OrderBy(x => x.Timestamp).ToList();

                var table = Ui.NewTable("Date & Time", "Tier", "Score", "Percent");

                foreach (ScoreRecord r in ordered)
                {
                    table.AddRow(
                        r.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                        Ui.TierMarkup(r.Difficulty),
                        $"{r.Score}/{r.Total}",
                        $"{r.Percentage:0}%");
                }

                Ui.ShowTable(table);

                // Bar chart of the most recent 5 quizzes
                var last5 = ordered.Skip(System.Math.Max(0, ordered.Count - 5)).ToList();
                ChartHelper.ShowProgressChart(
                    "Your Last Quizzes",
                    last5.Select((r, i) => ($"Quiz {i + 1} - {r.Difficulty}", r.Percentage)).ToList());
            }
            InputHelper.Pause("Press Enter to return to the Student Portal...");
        }

        // ==========================================
        // STORY READING (CATEGORICAL)
        // ==========================================
        private void ReadStoriesMenu()
        {
            while (true)
            {
                AnsiConsole.Clear();

                List<Story> allStories = FileManager.LoadStories()
                    .Where(s => s.GradeLevel == _student.GradeLevel)
                    .ToList();

                int easyCount = allStories.Count(s => s.Difficulty.Equals("Easy", StringComparison.OrdinalIgnoreCase));
                int medCount = allStories.Count(s => s.Difficulty.Equals("Medium", StringComparison.OrdinalIgnoreCase));
                int diffCount = allStories.Count(s => s.Difficulty.Equals("Difficult", StringComparison.OrdinalIgnoreCase));

                string tier = Ui.ChooseTier("Select difficulty tier to read stories",
                    $"Welcome, {_student.Username}",
                    $"[bold]STORIES - GRADE {_student.GradeLevel}[/]\n[grey]Easy: {easyCount} | Medium: {medCount} | Difficult: {diffCount}[/]");

                if (tier == null) return;

                List<Story> stories = allStories
                    .Where(s => s.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (stories.Count == 0)
                {
                    AnsiConsole.Clear();
                    Ui.Banner($"{tier} stories (Grade {_student.GradeLevel})");
                    Ui.Note($"No {tier.ToLower()} stories found for Grade {_student.GradeLevel} yet. Ask your teacher to add some!");
                    InputHelper.Pause("Press Enter to return...");
                    continue;
                }

                var storyChoices = new List<string>();
                for (int i = 0; i < stories.Count; i++)
                {
                    storyChoices.Add($"{i + 1}. {stories[i].Title}");
                }
                storyChoices.Add("Back");

                AnsiConsole.Clear();
                int selectedIndex = Ui.Choose("Select a story to read", storyChoices,
                    $"{tier} stories", $"[bold]GRADE {_student.GradeLevel}[/]");

                if (selectedIndex < 0 || selectedIndex >= stories.Count) continue;

                Story chosenStory = stories[selectedIndex];
                AnsiConsole.Clear();
                Ui.Banner(chosenStory.Title, $"Grade {chosenStory.GradeLevel} - {chosenStory.Difficulty} Tier");
                Ui.TextBox("Story", chosenStory.Content);

                InputHelper.Pause("Press Enter to finish reading...");
            }
        }

        // ==========================================
        // VOCABULARY VIEWING (CATEGORICAL)
        // ==========================================
        private void ViewVocabularyMenu()
        {
            while (true)
            {
                AnsiConsole.Clear();

                List<VocabularyWord> allWords = FileManager.LoadVocabulary()
                    .Where(w => w.GradeLevel == _student.GradeLevel)
                    .ToList();

                int easyCount = allWords.Count(w => w.Difficulty.Equals("Easy", StringComparison.OrdinalIgnoreCase));
                int medCount = allWords.Count(w => w.Difficulty.Equals("Medium", StringComparison.OrdinalIgnoreCase));
                int diffCount = allWords.Count(w => w.Difficulty.Equals("Difficult", StringComparison.OrdinalIgnoreCase));

                string tier = Ui.ChooseTier("Select difficulty tier for vocabulary words",
                    $"Welcome, {_student.Username}",
                    $"[bold]VOCABULARY - GRADE {_student.GradeLevel}[/]\n[grey]Easy: {easyCount} | Medium: {medCount} | Difficult: {diffCount}[/]");

                if (tier == null) return;

                AnsiConsole.Clear();
                Ui.Banner($"{tier} vocabulary (Grade {_student.GradeLevel})");

                List<VocabularyWord> tierWords = allWords
                    .Where(w => w.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                if (tierWords.Count == 0)
                {
                    Ui.Note($"No {tier.ToLower()} vocabulary words found for Grade {_student.GradeLevel} yet.");
                }
                else
                {
                    var table = Ui.NewTable("No.", "Word", "Definition / Clue", "Difficulty");

                    for (int i = 0; i < tierWords.Count; i++)
                    {
                        table.AddRow(
                            (i + 1).ToString(),
                            $"[bold]{InputHelper.Esc(tierWords[i].Word)}[/]",
                            InputHelper.Esc(tierWords[i].Definition),
                            Ui.TierMarkup(tierWords[i].Difficulty)
                        );
                    }

                    Ui.ShowTable(table);
                }

                InputHelper.Pause("Press Enter to return...");
            }
        }
    }
}