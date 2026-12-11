using System;
using System.Globalization;

namespace StorybookSpellingApp
{
    public class ScoreRecord
    {
        public string StudentName { get; private set; }
        public int GradeLevel { get; private set; }
        public string Difficulty { get; private set; }
        public int Score { get; private set; }
        public int Total { get; private set; }
        public int Errors { get; private set; }
        public int MissedAfterHint { get; private set; }
        public int NeededHint { get { return Errors - MissedAfterHint; } }
        public double Percentage { get; private set; }
        public DateTime Timestamp { get; private set; }

        public ScoreRecord(string studentName, int gradeLevel, string difficulty, int score, int total,
                    int errors, double percentage, int missedAfterHint = 0)
        {
            if (total <= 0) throw new ArgumentException("Total questions must be greater than zero.", nameof(total));

            StudentName = studentName ?? "";
            GradeLevel = gradeLevel;
            Difficulty = difficulty ?? "Easy";
            Score = score;
            Total = total;
            Errors = errors;
            Percentage = percentage;
            MissedAfterHint = missedAfterHint;
            Timestamp = DateTime.Now;
        }

        // Converts the record into a culture-invariant delimited string line for text file storage
        public string ToFileLine()
        {
            return $"{Timestamp.ToString("o", CultureInfo.InvariantCulture)}|{StudentName}|{GradeLevel}|{Difficulty}|{Score.ToString(CultureInfo.InvariantCulture)}|{Total.ToString(CultureInfo.InvariantCulture)}|{Errors.ToString(CultureInfo.InvariantCulture)}|{Percentage.ToString(CultureInfo.InvariantCulture)}|{MissedAfterHint.ToString(CultureInfo.InvariantCulture)}";
        }

        // TryParse method with invariant parsing to prevent regional formatting crashes
        public static bool TryParse(string line, out ScoreRecord record)
        {
            record = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            var parts = line.Split('|');
            if (parts.Length < 8) return false;

            if (DateTime.TryParse(parts[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime timestamp) &&
                int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int gradeLevel) &&
                int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int score) &&
                int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int total) &&
                int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int errors) &&
                double.TryParse(parts[7], NumberStyles.Float, CultureInfo.InvariantCulture, out double percentage))
            {
                if (total <= 0) return false;

                int missed = 0;
                if (parts.Length >= 9)
                    int.TryParse(parts[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out missed);

                record = new ScoreRecord(parts[1], gradeLevel, parts[3], score, total, errors, percentage, missed)
                {
                    Timestamp = timestamp
                };
                return true;
            }
            return false;
        }
    }
}

