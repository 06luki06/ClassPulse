using System;
using System.Globalization;

namespace At.luki0606.ClassPulse.Data
{
    /// <summary>
    /// User preferences stored in <c>settings.json</c>.
    /// </summary>
    public class AppSettings
    {
        /// <summary>
        /// Gets or sets the theme: <c>System</c>, <c>Light</c> or <c>Dark</c>.
        /// </summary>
        public string Theme { get; set; } = "System";
        /// <summary>
        /// Gets or sets the two-letter UI language code: <c>de</c> or <c>en</c>.
        /// Defaults to <c>de</c> when the system UI language is German, and <c>en</c> otherwise.
        /// </summary>
        public string Language { get; set; } = GetDefaultLanguage();
        /// <summary>
        /// Gets or sets a value indicating whether ClassPulse checks GitHub Releases for updates on startup.
        /// </summary>
        public bool CheckForUpdatesOnStartup { get; set; } = true;

        /// <summary>
        /// Returns the supported UI language code matching the given culture, or the current system UI culture if omitted.
        /// </summary>
        /// <param name="uiCulture">The culture to inspect, or <see langword="null"/> to use <see cref="CultureInfo.CurrentUICulture"/>.</param>
        /// <returns><c>de</c> for German cultures; otherwise <c>en</c>.</returns>
        public static string GetDefaultLanguage(CultureInfo? uiCulture = null)
        {
            CultureInfo effectiveCulture = uiCulture ?? CultureInfo.CurrentUICulture;
            return string.Equals(effectiveCulture.TwoLetterISOLanguageName, "de", StringComparison.OrdinalIgnoreCase)
                ? "de"
                : "en";
        }
    }
}
