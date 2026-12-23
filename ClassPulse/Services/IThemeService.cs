namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Reads and applies the application UI theme (<c>System</c>, <c>Light</c> or <c>Dark</c>).
    /// </summary>
    public interface IThemeService
    {
        /// <summary>
        /// Gets the currently active theme name (<c>System</c>, <c>Light</c> or <c>Dark</c>).
        /// </summary>
        string CurrentTheme { get; }

        /// <summary>
        /// Applies the given theme name to the running application.
        /// </summary>
        /// <param name="theme">The theme name: <c>Dark</c>, <c>Light</c>, or <c>System</c>.</param>
        void ApplyTheme(string theme);
    }
}
