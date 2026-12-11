using System;
using System.Security.Cryptography;
using System.Text;

namespace StorybookSpellingApp
{
    /// <summary>
    /// Abstract base class for all accounts (abstraction + inheritance).
    /// Each role says what its Role is and which Portal (menu) it opens.
    /// Passwords are stored as SHA-256 hashes.
    /// </summary>
    public abstract class User
    {
        public string Username { get; private set; }
        public string PasswordHash { get; private set; }
        public abstract string Role { get; }

        // protected constructor: only derived classes can call it
        protected User(string username, string passwordHash)
        {
            Username = username;
            PasswordHash = passwordHash;
        }

        /// <summary>Each role creates its own menu (runtime polymorphism).</summary>
        public abstract Portal CreatePortal();

        public bool CheckPassword(string password)
        {
            return PasswordHash == HashPassword(password);
        }

        public virtual string ToFileLine()
        {
            return $"{Username}|{PasswordHash}|{Role}";
        }

        public static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password ?? ""));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        public static bool TryParse(string line, out User result)
        {
            result = null;
            if (string.IsNullOrWhiteSpace(line)) return false;

            string[] parts = line.Split('|');
            if (parts.Length < 3) return false;

            string role = parts[2].Trim();

            if (role.Equals("Teacher", StringComparison.OrdinalIgnoreCase))
            {
                int grade = 1;
                if (parts.Length >= 4)
                {
                    if (parts[3].StartsWith("GradeLevel="))
                        int.TryParse(parts[3].Substring("GradeLevel=".Length), out grade);
                    else
                        int.TryParse(parts[3], out grade);
                }
                result = new Teacher(parts[0], parts[1], grade);
            }
            else if (role.Equals("Parent", StringComparison.OrdinalIgnoreCase))
            {
                string linkedStudent = parts.Length > 3 ? parts[3] : "";
                result = new Parent(parts[0], parts[1], linkedStudent);
            }
            else if (role.Equals("Student", StringComparison.OrdinalIgnoreCase))
            {
                int grade = 1;
                string teacherName = "Unassigned";
                string parentName = "";
                string classCode = "";

                for (int i = 3; i < parts.Length; i++)
                {
                    if (parts[i].StartsWith("GradeLevel="))
                        int.TryParse(parts[i].Substring("GradeLevel=".Length), out grade);
                    else if (parts[i].StartsWith("Teacher="))
                        teacherName = parts[i].Substring("Teacher=".Length);
                    else if (parts[i].StartsWith("Parent="))
                        parentName = parts[i].Substring("Parent=".Length);
                    else if (parts[i].StartsWith("Class="))
                        classCode = parts[i].Substring("Class=".Length);
                    else if (int.TryParse(parts[i], out int legacyGrade))
                        grade = legacyGrade;
                }

                result = new Student(parts[0], parts[1], grade, teacherName, parentName, classCode);
            }

            return result != null;
        }
    }

    public class Teacher : User
    {
        public override string Role { get { return "Teacher"; } }
        public int GradeLevel { get; private set; }

        public Teacher(string username, string passwordHash, int gradeLevel = 1) : base(username, passwordHash)
        {
            GradeLevel = gradeLevel;
        }

        public override Portal CreatePortal()
        {
            return new TeacherPortal((Teacher)this);
        }

        public override string ToFileLine()
        {
            return $"{Username}|{PasswordHash}|{Role}|GradeLevel={GradeLevel}";
        }
    }

    /// <summary>A parent guides young students (grades 1-3) and registers their accounts.</summary>
    public class Parent : User
    {
        public override string Role { get { return "Parent"; } }

        /// <summary>Only used by older data files; new children store the parent's name instead.</summary>
        public string LinkedStudent { get; private set; }

        public Parent(string username, string passwordHash, string linkedStudent = "") : base(username, passwordHash)
        {
            LinkedStudent = linkedStudent ?? "";
        }

        public override Portal CreatePortal()
        {
            return new ParentPortal(this);
        }

        /// <summary>A parent can have many children.</summary>
        public bool IsParentOf(Student student)
        {
            if (string.Equals(student.ParentName, Username, StringComparison.OrdinalIgnoreCase)) return true;
            return LinkedStudent.Length > 0 &&
                   string.Equals(student.Username, LinkedStudent, StringComparison.OrdinalIgnoreCase);
        }

        public override string ToFileLine()
        {
            return LinkedStudent.Length == 0
                ? base.ToFileLine()
                : $"{Username}|{PasswordHash}|{Role}|{LinkedStudent}";
        }
    }

    public class Student : User
    {
        public override string Role { get { return "Student"; } }
        public int GradeLevel { get; private set; }
        public string TeacherName { get; private set; }
        public string ParentName { get; private set; }
        public string ClassCode { get; private set; }

        /// <summary>True once a teacher has added the student to a class.</summary>
        public bool IsAssigned
        {
            get
            {
                return !string.IsNullOrWhiteSpace(TeacherName) &&
                       !TeacherName.Equals("Unassigned", StringComparison.OrdinalIgnoreCase);
            }
        }

        public Student(string username, string passwordHash, int gradeLevel = 1,
                       string teacherName = "Unassigned", string parentName = "",
                       string classCode = "") : base(username, passwordHash)
        {
            GradeLevel = gradeLevel;
            TeacherName = teacherName ?? "Unassigned";
            ParentName = parentName ?? "";
            ClassCode = classCode ?? "";
        }

        /// <summary>Puts the student in a teacher's class (or back to Unassigned with no code).</summary>
        public void AssignTeacher(string teacherName, string classCode = "")
        {
            TeacherName = teacherName;
            ClassCode = classCode ?? "";
        }

        /// <summary>Removes the link to a parent (used when the parent deletes their account but keeps the child).</summary>
        public void UnlinkParent()
        {
            ParentName = "";
        }




        public override Portal CreatePortal()
        {
            return new StudentPortal(this);
        }

        public override string ToFileLine()
        {
            string line = $"{Username}|{PasswordHash}|{Role}|GradeLevel={GradeLevel}|Teacher={TeacherName}";
            if (ParentName.Length > 0) line += $"|Parent={ParentName}";
            if (ClassCode.Length > 0) line += $"|Class={ClassCode}";
            return line;
        }
    }
}