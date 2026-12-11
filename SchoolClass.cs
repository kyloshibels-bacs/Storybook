using System;
using System.Collections.Generic;
using System.Linq;

namespace StorybookSpellingApp
{
    /// <summary>A teacher's class: name, grade and a join code that parents can use.</summary>
    public class SchoolClass
    {
        private const string CodeChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public string ClassName { get; private set; }
        public string TeacherUsername { get; private set; }
        public int GradeLevel { get; private set; }
        public string JoinCode { get; private set; }

        public SchoolClass(string className, string teacherUsername, int gradeLevel, string joinCode)
        {
            ClassName = (className ?? "").Trim();
            TeacherUsername = teacherUsername ?? "";
            GradeLevel = gradeLevel;
            JoinCode = (joinCode ?? "").Trim().ToUpperInvariant();
        }

        public static bool IsValidName(string text)
        {
            return !string.IsNullOrWhiteSpace(text) && text.Trim().Length <= 30 && !text.Contains("|");
        }

        /// <summary>Creates a code like G2-K7P4 that is not already used.</summary>
        public static string GenerateCode(int grade, IEnumerable<string> existingCodes)
        {
            var taken = new HashSet<string>(existingCodes, StringComparer.OrdinalIgnoreCase);
            Random rnd = new Random();
            while (true)
            {
                string suffix = new string(Enumerable.Range(0, 4)
                    .Select(_ => CodeChars[rnd.Next(CodeChars.Length)]).ToArray());
                string code = $"G{grade}-{suffix}";
                if (!taken.Contains(code)) return code;
            }
        }

        /// <summary>File format: ClassName|TeacherUsername|GradeLevel|JoinCode</summary>
        public string ToFileLine()
        {
            return $"{ClassName}|{TeacherUsername}|{GradeLevel}|{JoinCode}";
        }

        public static bool TryParse(string line, out SchoolClass result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            string[] parts = line.Split('|');
            if (parts.Length < 4) return false;
            if (!int.TryParse(parts[2], out int grade)) return false;
            if (string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[3])) return false;

            result = new SchoolClass(parts[0], parts[1], grade, parts[3]);
            return true;
        }
    }
}