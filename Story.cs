using System;
using System.Globalization;

namespace StorybookSpellingApp
{
    public class Story
    {
        public string Title { get; private set; }
        public string Content { get; private set; }
        public int GradeLevel { get; private set; }
        public string Difficulty { get; private set; }

        public DateTime DateAdded { get; private set; }

        public Story(string title, string content, int gradeLevel, string difficulty, DateTime? dateAdded = null)
        {
            title = (title ?? "").Trim();
            content = (content ?? "").Trim();

            if (string.IsNullOrWhiteSpace(title) || title.Length > 100 || title.Contains("|"))
                throw new ArgumentException("Invalid story title. Cannot be empty, exceed 100 characters, or contain '|'.");

            if (string.IsNullOrWhiteSpace(content) || content.Length > 5000 || content.Contains("|"))
                throw new ArgumentException("Invalid story content. Cannot be empty, exceed 5000 characters, or contain '|'.");

            Title = title;
            Content = content;
            GradeLevel = gradeLevel;
            Difficulty = VocabularyWord.NormalizeTier(difficulty);
            DateAdded = (dateAdded ?? DateTime.Now).Date;
        }

        public string ToFileLine()
        {
            string safeContent = Content.Replace("\r\n", "\\n").Replace("\n", "\\n");
            return $"{Title}|{safeContent}|{GradeLevel}|{Difficulty}|{DateAdded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        public static bool TryParse(string line, out Story result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            string[] parts = line.Split('|');
            if (parts.Length < 4) return false;

            string title = parts[0];
            string content = parts[1].Replace("\\n", "\n");
            if (!int.TryParse(parts[2], out int grade)) return false;
            string difficulty = parts[3];

            DateTime? added = null;
            if (parts.Length >= 5 &&
                DateTime.TryParseExact(parts[4].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
            {
                added = d;
            }

            try
            {
                result = new Story(title, content, grade, difficulty, added);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
