namespace StorybookSpellingApp
{
    /// <summary>
    /// Abstract base class for the menus (abstraction). It cannot be created directly;
    /// TeacherPortal, StudentPortal and ParentPortal must override ShowMenu().
    /// </summary>
    public abstract class Portal
    {
        // protected: visible to this class and its derived classes only
        protected User CurrentUser { get; private set; }

        protected Portal(User user)
        {
            CurrentUser = user;
        }

        public abstract void ShowMenu();
    }
}
