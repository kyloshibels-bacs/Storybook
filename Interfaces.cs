namespace StorybookSpellingApp
{
    // Interfaces define a contract: a class that implements one must provide every member.

    /// <summary>Teacher ability: maintain the vocabulary list.</summary>
    public interface IVocabularyManager
    {
        void AddWord();
        void ViewWords();
        void EditWord();
        void DeleteWord();
    }

    /// <summary>Teacher ability: review student performance.</summary>
    public interface IReportViewer
    {
        void ViewAllScores();
        void ViewProgressSummary();
    }

    /// <summary>Taking a quiz and reviewing results (Student alone, or Parent guiding a child).</summary>
    public interface IQuizTaker
    {
        void RunQuiz();
        void ViewHistory();
    }

    /// <summary>Parent ability: manage the children's accounts.</summary>
    public interface IChildManager
    {
        void AddChild();
        void ViewChildren();
        void DeleteChild();
    }
}