using Spectre.Console;
using System;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Console input/output helpers and all input validation rules.
    /// internal: only this program (assembly) can use it.
    /// </summary>
    internal static class InputHelper
    {
        // ---------- Input ----------
        public static string ReadLine(string prompt)
        {
            Console.Write(prompt);
            return (Console.ReadLine() ?? "").Trim();
        }

        public static bool IsBack(string input)
        {
            return string.Equals((input ?? "").Trim(), "B", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Boxed Yes / No menu (Up/Down + Enter, or press 1 / 2).</summary>
        public static bool ConfirmYesNo(string prompt)
        {
            int pick = MenuBox.Show("Confirm", new[] { "Yes", "No" }, null,
            "Please confirm", Esc((prompt ?? "").Trim()));
            return pick == 0;
        }

        // ---------- Validation ----------
        /// <summary>Words must be 2-30 letters only (no digits, spaces, or symbols).</summary>
        public static bool IsValidWord(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 2 || text.Length > 30) return false;
            foreach (char c in text)
            {
                if (!char.IsLetter(c)) return false;
            }
            return true;
        }

        /// <summary>Definitions: not empty, max 200 chars, and no '|' (reserved as the file separator).</summary>
        public static bool IsValidDefinition(string text)
        {
            return !string.IsNullOrWhiteSpace(text) && text.Length <= 200 && !text.Contains("|");
        }

        /// <summary>Usernames: 3-25 letters, digits, or spaces.</summary>
        public static bool IsValidUsername(string text)
        {
            if (string.IsNullOrWhiteSpace(text) || text.Length < 3 || text.Length > 25) return false;
            foreach (char c in text)
            {
                // Allow letters, digits, and spaces
                if (!char.IsLetterOrDigit(c) && c != ' ') return false;
            }
            return true;
        }

        // ---------- Output ----------
        /// <summary>
        /// Makes user-typed text safe to print with Spectre markup
        /// (otherwise a '[' in a definition would crash the screen).
        /// </summary>
        public static string Esc(string text)
        {
            return Markup.Escape(text ?? "");
        }

        public static void ShowError(string message)
        {
            Ui.Error(Esc((message ?? "").Trim()));
        }

        public static void ShowSuccess(string message)
        {
            Ui.Success(Esc((message ?? "").Trim()));
        }

        public static void Pause(string message = "Press Enter to continue...")
        {
            Ui.Pause(message);
        }
    }
}

