using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Spectre.Console;

namespace StorybookSpellingApp
{
    public static class ReportExporter
    {
        private static readonly string ReportsDirectory = Path.Combine(AppContext.BaseDirectory, "Reports");

        private static void EnsureDirectoryExists()
        {
            if (!Directory.Exists(ReportsDirectory))
            {
                Directory.CreateDirectory(ReportsDirectory);
            }
        }

        /// <summary>Students of this teacher, limited to one class when cls is given (null = all classes).</summary>
        private static List<Student> GetStudentsForExport(string teacherUsername, SchoolClass cls)
        {
            List<Student> students = FileManager.LoadStudentsOfTeacher(teacherUsername);
            if (cls == null) return students;

            return students
                .Where(s => s.ClassCode.Equals(cls.JoinCode, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>Makes a class name safe to use inside a file name.</summary>
        private static string SafeName(string text)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                text = text.Replace(c, '_');
            return text.Replace(' ', '_');
        }

        /// <summary>Text shown on the "Class" line of a report.</summary>
        private static string ClassLabel(SchoolClass cls)
        {
            return cls == null ? "All classes" : cls.ClassName;
        }


        public static string ExportStudentReport(string studentUsername, int gradeLevel)
        {
            try
            {
                EnsureDirectoryExists();

                List<ScoreRecord> scores = FileManager.LoadScores()
                    .Where(r => r.StudentName.Equals(studentUsername, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.Timestamp)
                    .ToList();

                string fileName = $"Report_{studentUsername}_Grade{gradeLevel}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(ReportsDirectory, fileName);

                using (StreamWriter writer = new StreamWriter(filePath))
                {
                    writer.WriteLine("==========================================================");
                    writer.WriteLine("        STORYBOOK SPELLING APP - STUDENT PROGRESS REPORT   ");
                    writer.WriteLine("==========================================================");
                    writer.WriteLine($"Generated On : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine($"Student Name : {studentUsername}");
                    writer.WriteLine($"Grade Level  : Grade {gradeLevel}");
                    writer.WriteLine("----------------------------------------------------------");

                    if (scores.Count == 0)
                    {
                        writer.WriteLine("Status       : No completed quizzes found on record.");
                    }
                    else
                    {
                        int totalQuizzes = scores.Count;
                        int totalCorrect = scores.Sum(s => s.Score);
                        int totalQuestions = scores.Sum(s => s.Total);
                        int totalMistakes = scores.Sum(s => s.Errors);
                        double overallPercentage = ((double)totalCorrect / totalQuestions) * 100;
                        double bestScore = scores.Max(s => s.Percentage);

                        writer.WriteLine($"Total Quizzes Attempted : {totalQuizzes}");
                        writer.WriteLine($"Overall Correct Answers : {totalCorrect} / {totalQuestions}");
                        writer.WriteLine($"Total Mistakes Recorded : {totalMistakes}");
                        writer.WriteLine($"Missed Even With Hint   : {scores.Sum(s => s.MissedAfterHint)}");
                        writer.WriteLine($"Best Single Quiz Score  : {bestScore:0}%");
                        writer.WriteLine($"Cumulative Progress     : {overallPercentage:0.0}%");
                        writer.WriteLine("----------------------------------------------------------");
                        writer.WriteLine("QUIZ HISTORY DETAIL:");
                        writer.WriteLine(string.Format("{0,-20} | {1,-10} | {2,-8} | {3,-10} | {4,-8}", "Date & Time", "Tier", "Score", "Mistakes", "Percent"));
                        writer.WriteLine(new string('-', 68));

                        foreach (var record in scores)
                        {
                            writer.WriteLine(string.Format(
                                "{0,-20} | {1,-10} | {2,-8} | {3,-10} | {4,-8}",
                                record.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                                record.Difficulty,
                                $"{record.Score}/{record.Total}",
                                record.Errors,
                                $"{record.Percentage:0}%"
                            ));
                        }
                    }

                    writer.WriteLine("==========================================================");
                    writer.WriteLine("                      END OF REPORT                       ");
                    writer.WriteLine("==========================================================");
                }

                return filePath;
            }
            catch (Exception ex)
            {
                Ui.Error($"Error saving student report: {InputHelper.Esc(ex.Message)}");
                InputHelper.Pause("Press Enter to continue...");
                return string.Empty;
            }
        }

        /// <summary>
        /// Exports a class summary. Pass a SchoolClass to export just that class,
        /// or leave cls as null to include every class of the teacher.
        /// </summary>
        public static string ExportClassReport(int gradeLevel, string teacherUsername, SchoolClass cls = null)
        {
            try
            {
                EnsureDirectoryExists();

                // Only students this teacher added to their class (never unassigned ones)
                List<Student> students = GetStudentsForExport(teacherUsername, cls);
                List<ScoreRecord> allScores = FileManager.LoadScores();

                string classPart = cls == null ? "" : $"_{SafeName(cls.ClassName)}";
                string fileName = $"ClassReport_Grade{gradeLevel}{classPart}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(ReportsDirectory, fileName);

                using (StreamWriter writer = new StreamWriter(filePath))
                {
                    writer.WriteLine("==========================================================");
                    writer.WriteLine("      STORYBOOK SPELLING APP - CLASS SUMMARY REPORT       ");
                    writer.WriteLine("==========================================================");
                    writer.WriteLine($"Generated On : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine($"Grade Level  : Grade {gradeLevel}");
                    writer.WriteLine($"Class        : {ClassLabel(cls)}");
                    writer.WriteLine($"Total Students Enrolled : {students.Count}");
                    writer.WriteLine("----------------------------------------------------------");

                    if (students.Count == 0)
                    {
                        writer.WriteLine(cls == null
                            ? "No students have been added to your class yet."
                            : "No students have been added to this class yet.");
                    }
                    else
                    {
                        writer.WriteLine("STUDENT PERFORMANCE SUMMARY:");
                        writer.WriteLine(string.Format("{0,-20} | {1,-10} | {2,-12} | {3,-16}", "Student Name", "Quizzes", "Total Score", "Overall Progress"));
                        writer.WriteLine(new string('-', 66));

                        foreach (var student in students)
                        {
                            var studentScores = allScores
                                .Where(s => s.StudentName.Equals(student.Username, StringComparison.OrdinalIgnoreCase))
                                .ToList();

                            if (studentScores.Count == 0)
                            {
                                writer.WriteLine(string.Format("{0,-20} | {1,-10} | {2,-12} | {3,-16}", student.Username, "0", "0/0", "N/A"));
                            }
                            else
                            {
                                int correct = studentScores.Sum(s => s.Score);
                                int total = studentScores.Sum(s => s.Total);
                                double progress = ((double)correct / total) * 100;

                                writer.WriteLine(string.Format(
                                    "{0,-20} | {1,-10} | {2,-12} | {3,-16}",
                                    student.Username,
                                    studentScores.Count,
                                    $"{correct}/{total}",
                                    $"{progress:0.0}%"));
                            }
                        }
                    }

                    writer.WriteLine("==========================================================");
                    writer.WriteLine("                      END OF REPORT                       ");
                    writer.WriteLine("==========================================================");
                }

                return filePath;
            }
            catch (Exception ex)
            {
                Ui.Error($"Error saving class report: {InputHelper.Esc(ex.Message)}");
                InputHelper.Pause("Press Enter to continue...");
                return string.Empty;
            }
        }

        /// <summary>
        /// Exports quiz records of one difficulty tier. Pass a SchoolClass to export just
        /// that class, or leave cls as null to include every class of the teacher.
        /// </summary>
        public static string ExportTierReport(int gradeLevel, string tier, string teacherUsername, SchoolClass cls = null)
        {
            try
            {
                EnsureDirectoryExists();

                List<ScoreRecord> records = FileManager.LoadScores();

                var gradeStudentNames = GetStudentsForExport(teacherUsername, cls)
                    .Select(s => s.Username)
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);

                var filteredRecords = records
                    .Where(r => gradeStudentNames.Contains(r.StudentName) &&
                                r.Difficulty.Equals(tier, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.Timestamp)
                    .ToList();

                string classPart = cls == null ? "" : $"_{SafeName(cls.ClassName)}";
                string fileName = $"TierReport_Grade{gradeLevel}{classPart}_{tier}_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                string filePath = Path.Combine(ReportsDirectory, fileName);

                using (StreamWriter writer = new StreamWriter(filePath))
                {
                    writer.WriteLine("==========================================================");
                    writer.WriteLine($"   STORYBOOK SPELLING APP - {tier.ToUpper()} TIER REPORT");
                    writer.WriteLine("==========================================================");
                    writer.WriteLine($"Generated On : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                    writer.WriteLine($"Grade Level  : Grade {gradeLevel}");
                    writer.WriteLine($"Class        : {ClassLabel(cls)}");
                    writer.WriteLine($"Tier Filter  : {tier}");
                    writer.WriteLine("----------------------------------------------------------");

                    if (filteredRecords.Count == 0)
                    {
                        writer.WriteLine("No quiz records found for this tier.");
                    }
                    else
                    {
                        writer.WriteLine(string.Format("{0,-20} | {1,-15} | {2,-8} | {3,-10} | {4,-8}", "Date & Time", "Student Name", "Score", "Mistakes", "Percent"));
                        writer.WriteLine(new string('-', 73));

                        foreach (var r in filteredRecords)
                        {
                            writer.WriteLine(string.Format(
                                "{0,-20} | {1,-15} | {2,-8} | {3,-10} | {4,-8}",
                                r.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                                r.StudentName,
                                $"{r.Score}/{r.Total}",
                                r.Errors,
                                $"{r.Percentage:0}%"
                            ));
                        }
                    }

                    writer.WriteLine("==========================================================");
                    writer.WriteLine("                      END OF REPORT                       ");
                    writer.WriteLine("==========================================================");
                }

                return filePath;
            }
            catch (Exception ex)
            {
                Ui.Error($"Error saving tier report: {InputHelper.Esc(ex.Message)}");
                InputHelper.Pause("Press Enter to continue...");
                return string.Empty;
            }
        }
    }
}