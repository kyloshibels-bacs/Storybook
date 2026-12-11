using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace StorybookSpellingApp
{
    /// <summary>
    /// All reading and writing of data files (encapsulation).
    /// The files are stored next to the .exe, wherever the program is launched from.
    /// </summary>
    internal static class FileManager
    {
        private static readonly string UserFile = Path.Combine(AppContext.BaseDirectory, "Users.txt");
        private static readonly string VocabFile = Path.Combine(AppContext.BaseDirectory, "Vocabulary.txt");
        private static readonly string ScoreFile = Path.Combine(AppContext.BaseDirectory, "Scores.txt");
        private static readonly string StoryFile = Path.Combine(AppContext.BaseDirectory, "Stories.txt");
        private static readonly string ClassFile = Path.Combine(AppContext.BaseDirectory, "Classes.txt");


        private static bool IsIoError(Exception ex)
        {
            return ex is IOException || ex is UnauthorizedAccessException;
        }

        // ---------- small safe helpers ----------
        private static string[] ReadLinesSafe(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllLines(path) : new string[0];
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                InputHelper.ShowError($"Could not read {Path.GetFileName(path)}: {ex.Message}");
                return new string[0];
            }
        }

        private static bool WriteLinesSafe(string path, IEnumerable<string> lines)
        {
            try
            {
                File.WriteAllLines(path, lines);
                return true;
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                InputHelper.ShowError($"Could not save {Path.GetFileName(path)}: {ex.Message}");
                return false;
            }
        }

        private static bool AppendLineSafe(string path, string line)
        {
            try
            {
                File.AppendAllText(path, line + Environment.NewLine);
                return true;
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                InputHelper.ShowError($"Could not save to {Path.GetFileName(path)}: {ex.Message}");
                return false;
            }
        }

        // ---------- setup ----------
        public static void InitializeFiles()
        {
            try
            {
                if (!File.Exists(UserFile)) File.WriteAllText(UserFile, "");
                if (!File.Exists(ScoreFile)) File.WriteAllText(ScoreFile, "");
                if (!File.Exists(VocabFile)) File.WriteAllLines(VocabFile, DefaultWords());
                if (!File.Exists(StoryFile)) File.WriteAllText(StoryFile, "");
                if (!File.Exists(ClassFile)) File.WriteAllText(ClassFile, "");
            }
            catch (Exception ex) when (IsIoError(ex))
            {
                InputHelper.ShowError("Could not create data files: " + ex.Message);
            }
        }

        /// <summary>Starter words so a brand-new install can already run a quiz.</summary>
        private static string[] DefaultWords()
        {
            VocabularyWord[] words =
            {
                new VocabularyWord("CAT", "A small furry pet that says meow.", 1, "Easy"),
                new VocabularyWord("RABBIT", "A small animal with long ears that hops.", 1, "Medium"),
                new VocabularyWord("BANANA", "A long curved yellow fruit that monkeys love.", 1, "Difficult"),
                new VocabularyWord("SUN", "The bright star that gives us light and heat.", 2, "Easy"),
                new VocabularyWord("TURTLE", "A slow-moving reptile with a shell on its back.", 2, "Medium"),
                new VocabularyWord("FOREST", "A large area covered with many trees.", 2, "Difficult"),
                new VocabularyWord("KING", "The man who rules a kingdom.", 3, "Easy"),
                new VocabularyWord("CASTLE", "A large strong building where kings and queens live.", 3, "Medium"),
                new VocabularyWord("TREASURE", "A hidden collection of gold, jewels, and valuable things.", 3, "Difficult")
            };
            return words.Select(w => w.ToFileLine()).ToArray();
        }

        // ==========================================
        // USER MANAGEMENT
        // ==========================================
        public static List<User> LoadUsers()
        {
            List<User> users = new List<User>();
            foreach (string line in ReadLinesSafe(UserFile))
            {
                if (User.TryParse(line, out User user)) users.Add(user);
            }
            return users;
        }

        public static bool SaveUser(User user)
        {
            return AppendLineSafe(UserFile, user.ToFileLine());
        }

        public static bool UpdateUser(User updatedUser)
        {
            List<User> users = LoadUsers();
            for (int i = 0; i < users.Count; i++)
            {
                if (users[i].Username.Equals(updatedUser.Username, StringComparison.OrdinalIgnoreCase))
                {
                    users[i] = updatedUser;
                    break;
                }
            }
            return WriteLinesSafe(UserFile, users.Select(u => u.ToFileLine()));
        }

        /// <summary>Updates several users at once with a single file write.</summary>
        public static bool UpdateUsers(IEnumerable<User> updatedUsers)
        {
            List<User> users = LoadUsers();
            foreach (User updated in updatedUsers)
            {
                int index = users.FindIndex(u => u.Username.Equals(updated.Username, StringComparison.OrdinalIgnoreCase));
                if (index >= 0) users[index] = updated;
            }
            return WriteLinesSafe(UserFile, users.Select(u => u.ToFileLine()));
        }

        public static List<Student> LoadChildren(Parent parent)
        {
            return LoadUsers().OfType<Student>().Where(s => parent.IsParentOf(s)).ToList();
        }

        public static List<Student> LoadStudentsOfTeacher(string teacherUsername)
        {
            return LoadUsers().OfType<Student>()
                .Where(s => s.IsAssigned &&
                            s.TeacherName.Trim().Equals(teacherUsername.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        /// <summary>Removes accounts from Users.txt (matched by username AND role).</summary>
        public static bool DeleteUsers(IEnumerable<User> usersToDelete)
        {
            List<User> toDelete = usersToDelete.ToList();

            List<User> remaining = LoadUsers()
                .Where(u => !toDelete.Any(d =>
                    d.Username.Equals(u.Username, StringComparison.OrdinalIgnoreCase) &&
                    d.Role.Equals(u.Role, StringComparison.OrdinalIgnoreCase)))
                .ToList();

            return WriteLinesSafe(UserFile, remaining.Select(u => u.ToFileLine()));
        }

        /// <summary>Removes every saved quiz record that belongs to the given students.</summary>
        public static bool DeleteScoresOf(IEnumerable<string> studentNames)
        {
            var names = new HashSet<string>(studentNames, StringComparer.OrdinalIgnoreCase);

            List<ScoreRecord> remaining = LoadScores()
                .Where(r => !names.Contains(r.StudentName))
                .ToList();

            return WriteLinesSafe(ScoreFile, remaining.Select(r => r.ToFileLine()));
        }

        // ==========================================
        // VOCABULARY MANAGEMENT
        // ==========================================
        public static List<VocabularyWord> LoadVocabulary()
        {
            List<VocabularyWord> words = new List<VocabularyWord>();
            foreach (string line in ReadLinesSafe(VocabFile))
            {
                if (VocabularyWord.TryParse(line, out VocabularyWord word)) words.Add(word);
            }
            return words;
        }

        public static bool SaveVocabulary(List<VocabularyWord> words)
        {
            return WriteLinesSafe(VocabFile, words.Select(w => w.ToFileLine()));
        }

        // ==========================================
        // STORY MANAGEMENT
        // ==========================================
        public static List<Story> LoadStories()
        {
            List<Story> stories = new List<Story>();
            foreach (string line in ReadLinesSafe(StoryFile))
            {
                if (Story.TryParse(line, out Story story)) stories.Add(story);
            }
            return stories;
        }

        public static bool SaveStory(Story story)
        {
            return AppendLineSafe(StoryFile, story.ToFileLine());
        }

        // ==========================================
        // SCORE / PROGRESS MANAGEMENT
        // ==========================================
        public static List<ScoreRecord> LoadScores()
        {
            List<ScoreRecord> scores = new List<ScoreRecord>();
            foreach (string line in ReadLinesSafe(ScoreFile))
            {
                if (ScoreRecord.TryParse(line, out ScoreRecord record)) scores.Add(record);
            }
            return scores;
        }

        public static List<ScoreRecord> LoadScores(string studentName)
        {
            return LoadScores()
                .Where(r => r.StudentName.Equals(studentName, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }


        public static bool SaveScore(ScoreRecord record)
        {
            return AppendLineSafe(ScoreFile, record.ToFileLine());
        }

        public static bool LogQuizResult(ScoreRecord record)
        {
            return SaveScore(record);
        }

        // ==========================================
        // CLASS MANAGEMENT
        // ==========================================
        public static List<SchoolClass> LoadClasses()
        {
            List<SchoolClass> classes = new List<SchoolClass>();
            foreach (string line in ReadLinesSafe(ClassFile))
            {
                if (SchoolClass.TryParse(line, out SchoolClass c)) classes.Add(c);
            }
            return classes;
        }

        public static bool SaveClass(SchoolClass c)
        {
            return AppendLineSafe(ClassFile, c.ToFileLine());
        }

        public static bool SaveClasses(List<SchoolClass> classes)
        {
            return WriteLinesSafe(ClassFile, classes.Select(c => c.ToFileLine()));
        }

        public static SchoolClass FindClassByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            return LoadClasses().FirstOrDefault(c => c.JoinCode.Equals(code.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static SchoolClass FindClassByTeacher(string teacherUsername)
        {
            return LoadClasses().FirstOrDefault(c => c.TeacherUsername.Equals(teacherUsername, StringComparison.OrdinalIgnoreCase));
        }
    }
}