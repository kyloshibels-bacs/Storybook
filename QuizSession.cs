using System;
using System.Collections.Generic;
using System.Linq;
using Spectre.Console;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Manages an interactive student spelling quiz session, evaluating answers,
    /// providing guided hints on a first wrong try (which counts as a mistake),
    /// randomizing question order, and letting users choose question counts across all grade levels.
    /// </summary>
    public class QuizSession
    {
        private readonly string _studentName;
        private readonly int _gradeLevel;
        private readonly string _difficulty;

        public QuizSession(string studentName, int gradeLevel, string difficulty)
        {
            _studentName = studentName;
            _gradeLevel = gradeLevel;
            _difficulty = difficulty;
        }

        public void Run()
        {
            // Load vocabulary words filtered by grade level and difficulty tier
            List<VocabularyWord> vocabularyPool = FileManager.LoadVocabulary()
                .Where(w => w.GradeLevel == _gradeLevel && w.Difficulty.Equals(_difficulty, StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (vocabularyPool.Count == 0)
            {
                AnsiConsole.Clear();
                Ui.Banner($"Spelling quiz - Grade {_gradeLevel} ({_difficulty})");
                Ui.Note($"No quiz words found for Grade {_gradeLevel} ({_difficulty} tier).\n[grey]Please ask your teacher to add some vocabulary words first![/]");
                InputHelper.Pause("Press Enter to continue...");
                return;
            }

            // Ask how many questions the student/parent wants to take
            int total = AskQuestionCount(vocabularyPool.Count);
            if (total < 0) return; // User went back ('B')

            // Randomize question order and take the chosen question count
            Random rnd = new Random();
            List<VocabularyWord> questions = vocabularyPool.OrderBy(w => rnd.Next()).Take(total).ToList();

            int correctCount = 0;
            int mistakeCount = 0;
            int missedAfterHint = 0;
            int totalItems = questions.Count;
            string title = $"Spelling quiz - Grade {_gradeLevel} ({_difficulty})";

            for (int i = 0; i < totalItems; i++)
            {
                var q = questions[i];

                // Build visual block progress indicator (e.g., ■■□□□)
                string filledBlocks = new string('■', i);
                string emptyBlocks = new string('□', totalItems - i);
                string progressBarIndicator = $"[springgreen1]{filledBlocks}[/][grey]{emptyBlocks}[/]";

                string questionContext =
                    $"[bold cyan1]Question {i + 1} of {totalItems}[/]   {progressBarIndicator}\n\n" +
                    $"Spell the word for:\n[bold gold1]{InputHelper.Esc(q.Definition)}[/]";

                string studentAnswer = Ui.Ask(title, "Your answer", "Type B to quit the quiz", context: questionContext);

                if (InputHelper.IsBack(studentAnswer))
                {
                    if (InputHelper.ConfirmYesNo("Do you want to quit the quiz?"))
                    {
                        return;
                    }
                    i--;
                    continue;
                }

                if (studentAnswer.Trim().Equals(q.Word, StringComparison.OrdinalIgnoreCase))
                {
                    AnsiConsole.Clear();
                    Ui.Banner(title, $"Question {i + 1} of {totalItems}");

                    var successPanel = new Panel(new Markup("[bold springgreen1]Correct! Great job![/]\n"))
                        .Border(BoxBorder.Rounded)
                        .BorderStyle(Style.Parse("springgreen1"))
                        .Padding(2, 1);
                    AnsiConsole.Write(Align.Center(successPanel));

                    correctCount++;
                }
                else
                {
                    // First try was wrong -> Count as a mistake immediately, then show hint for a second try
                    mistakeCount++;

                    string hintContext = questionContext +
                        $"\n\n[yellow]Not quite! Here is a guided hint:[/]\n[deepskyblue1]Hint:[/] {InputHelper.Esc(q.GetGuidedHint())}";

                    string secondTry;
                    while (true)
                    {
                        secondTry = Ui.Ask(title, "Try again", "Type B to quit the quiz",
                            context: hintContext, maxLength: 40);

                        if (!InputHelper.IsBack(secondTry)) break;   // a real answer, move on

                        if (InputHelper.ConfirmYesNo("Do you want to quit the quiz?"))
                            return;                                   // they chose to quit

                        // they chose "No", so loop and ask "Try again" once more
                    }

                    AnsiConsole.Clear();
                    Ui.Banner(title, $"Question {i + 1} of {totalItems}");
                    if (secondTry.Trim().Equals(q.Word, StringComparison.OrdinalIgnoreCase))
                    {
                        var hintPanel = new Panel(new Markup("[bold springgreen1]Correct with the hint![/]\n[grey](Counted as a mistake due to hint usage)[/]"))
                            .Border(BoxBorder.Rounded)
                            .BorderStyle(Style.Parse("springgreen1"))
                            .Padding(2, 1);
                        AnsiConsole.Write(Align.Center(hintPanel));
                    }
                    else
                    {
                        missedAfterHint++;
                        var errorPanel = new Panel(new Markup($"[bold red]Incorrect.[/]\n[grey]The correct spelling was:[/] [bold gold1]{InputHelper.Esc(q.Word)}[/]"))
                            .Border(BoxBorder.Rounded)
                            .BorderStyle(Style.Parse("red"))
                            .Padding(2, 1);
                        AnsiConsole.Write(Align.Center(errorPanel));
                    }

                }

                // Pause after every question so the student can see their result
                if (i < totalItems - 1)
                {
                    InputHelper.Pause("Press Enter for the next question...");
                }
                else
                {
                    InputHelper.Pause("Press Enter to view your quiz results...");
                }

            }

            // Final score reflects only first-try correct answers
            int score = correctCount;

            // Calculate straight percentage based on first-try correct answers
            double finalPercentage = totalItems > 0 ? ((double)score / totalItems) * 100 : 0;

            // Save record using the positional constructor matching ScoreRecord signature
            ScoreRecord record = new ScoreRecord(_studentName, _gradeLevel, _difficulty, score, totalItems, mistakeCount, finalPercentage, missedAfterHint);
            FileManager.SaveScore(record);

            AnsiConsole.Clear();
            string scoreColor = finalPercentage >= 80 ? "springgreen1" : finalPercentage >= 50 ? "yellow" : "red";

            // Display completion summary with vibrant colors
            Ui.Banner("Quiz completed!", title);
            int neededHint = mistakeCount - missedAfterHint;

            var resultsPanel = new Panel(
                new Markup(
                    $"[bold]Final Score:[/] [{scoreColor}]{score} / {totalItems}[/]\n" +
                    $"[bold]Needed a hint:[/] [yellow]{neededHint}[/]\n" +
                    $"[bold]Missed even with the hint:[/] [red]{missedAfterHint}[/]\n" +
                    $"[bold]Final Percentage:[/] [{scoreColor}]{finalPercentage:0}%[/]"
                )
            ).Header("Your results").Border(BoxBorder.Rounded).BorderStyle(Style.Parse("cyan1")).Padding(2, 1);

            AnsiConsole.Write(Align.Center(resultsPanel));
            AnsiConsole.WriteLine();
            InputHelper.Pause("Press Enter to continue...");
        }

        /// <summary>
        /// Asks how many questions to answer out of the available pool.
        /// Pressing Enter selects all available questions; typing 'B' goes back.
        /// </summary>
        private int AskQuestionCount(int available)
        {
            string message = null;
            while (true)
            {
                string input = Ui.Ask($"Spelling quiz - Grade {_gradeLevel} ({_difficulty})",
                    "Number of questions",
                    $"1 to {available}. Press Enter for all.",
                    message,
                    maxLength: 6,
                    allowEmpty: true);

                if (InputHelper.IsBack(input)) return -1;
                if (string.IsNullOrWhiteSpace(input)) return available;

                if (int.TryParse(input, out int count) && count >= 1 && count <= available)
                {
                    return count;
                }

                message = $"Please enter a valid number from 1 to {available}.";
            }
        }
    }
}