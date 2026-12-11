using System;
using System.Collections.Generic;
using System.Globalization;

namespace StorybookSpellingApp
{
    /// <summary>
    /// One storybook word with its definition, grade level (1-3) and difficulty tier.
    /// Encapsulation: all setters are private, so a word can only change through Update().
    /// </summary>
    public class VocabularyWord
    {
        public static readonly string[] Tiers = { "Easy", "Medium", "Difficult" };

        public string Word { get; private set; }
        public string Definition { get; private set; }
        public int GradeLevel { get; private set; }
        public string Difficulty { get; private set; }
        public DateTime DateAdded { get; private set; }

        public VocabularyWord(string word, string definition, int gradeLevel = 1, string difficulty = "Easy", DateTime? dateAdded = null)
        {
            Word = (word ?? "").Trim().ToUpperInvariant();
            Definition = (definition ?? "").Trim();
            GradeLevel = gradeLevel;
            Difficulty = NormalizeTier(difficulty);
            DateAdded = (dateAdded ?? DateTime.Now).Date;
        }

        /// <summary>File format: WORD|Definition|GradeLevel|Difficulty|DateAdded (yyyy-MM-dd)</summary>
        public string ToFileLine()
        {
            return $"{Word}|{Definition}|{GradeLevel}|{Difficulty}|{DateAdded.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";
        }

        public static bool TryParse(string line, out VocabularyWord result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            string[] parts = line.Split('|');
            if (parts.Length < 2) return false;
            if (string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1])) return false;

            int grade = 1;
            if (parts.Length >= 3) int.TryParse(parts[2], out grade);
            if (grade < 1) grade = 1;

            string difficulty = parts.Length >= 4 ? parts[3] : "Easy";

            DateTime? added = null;
            if (parts.Length >= 5 &&
                DateTime.TryParseExact(parts[4].Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
            {
                added = d;
            }

            result = new VocabularyWord(parts[0], parts[1], grade, difficulty, added);
            return true;
        }

        // Method overloading: change the definition and tier only, or the word as well
        public void Update(string newDefinition, string newDifficulty)
        {
            Definition = (newDefinition ?? "").Trim();
            Difficulty = NormalizeTier(newDifficulty);
        }

        public void Update(string newWord, string newDefinition, string newDifficulty)
        {
            Word = (newWord ?? "").Trim().ToUpperInvariant();
            Update(newDefinition, newDifficulty);
        }

        /// <summary>Returns "Easy", "Medium" or "Difficult" (anything else becomes "Easy").</summary>
        public static string NormalizeTier(string tier)
        {
            foreach (string t in Tiers)
            {
                if (t.Equals((tier ?? "").Trim(), StringComparison.OrdinalIgnoreCase)) return t;
            }
            return "Easy";
        }

        public string GetGuidedHint()
        {
            if (Word.Length == 0) return "";
            return $"Starts with '{Word[0]}' and has {Word.Length} letters.";
        }

        
    }
}
