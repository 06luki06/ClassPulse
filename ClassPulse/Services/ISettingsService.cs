using At.luki0606.ClassPulse.Data;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Reads and writes application settings.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>
        /// Gets the error message from the last <see cref="LoadSettings"/> call, or <see langword="null"/> if loading succeeded or no file existed.
        /// </summary>
        string? LastLoadError { get; }

        /// <summary>
        /// Loads the settings, returning defaults if the file is missing or cannot be read.
        /// </summary>
        /// <returns>The loaded or default settings.</returns>
        AppSettings LoadSettings();

        /// <summary>
        /// Returns and clears <see cref="LastLoadError"/> so a startup load failure is reported once.
        /// </summary>
        /// <returns>The error message if the last load failed; otherwise <see langword="null"/>.</returns>
        string? ConsumeLoadError();

        /// <summary>
        /// Saves the settings to disk.
        /// </summary>
        /// <param name="settings">The settings to save.</param>
        /// <param name="errorMessage">The error message if saving failed; otherwise <see langword="null"/>.</param>
        /// <returns><see langword="true"/> if the settings were saved; <see langword="false"/> if saving failed.</returns>
        bool SaveSettings(AppSettings settings, out string? errorMessage);
    }
}
