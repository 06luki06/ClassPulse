using At.luki0606.ClassPulse.Data;
using System;
using System.IO;
using System.Text.Json;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// Reads and writes <see cref="AppSettings"/> as a JSON file.
    /// </summary>
    public class SettingsService
    {
        private readonly string _settingsFilePath;
        private readonly JsonSerializerOptions _jsonOptions = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// Gets the error message from the last <see cref="LoadSettings"/> call, or <see langword="null"/> if loading succeeded or no file existed.
        /// </summary>
        public string? LastLoadError { get; private set; }

        /// <summary>
        /// Initializes a new instance that uses <c>settings.json</c> in the application data folder.
        /// </summary>
        public SettingsService() : this(Path.Combine(Utils.GetAppdataFolderPath(), "settings.json"))
        {
        }

        /// <summary>
        /// Initializes a new instance that uses the given file.
        /// </summary>
        /// <param name="settingsFilePath">The path of the settings file.</param>
        public SettingsService(string settingsFilePath)
        {
            _settingsFilePath = settingsFilePath;
        }

        /// <summary>
        /// Loads the settings. If reading or parsing fails, <see cref="LastLoadError"/> is set and defaults are returned.
        /// A corrupt JSON file is copied to <c>.corrupt</c> so it is not lost on the next save.
        /// </summary>
        /// <returns>The stored settings, or the defaults if the file is missing or cannot be read.</returns>
        public AppSettings LoadSettings()
        {
            LastLoadError = null;

            if (!File.Exists(_settingsFilePath))
            {
                return new AppSettings();
            }

            try
            {
                string json = File.ReadAllText(_settingsFilePath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
            catch (JsonException ex)
            {
                LastLoadError = ex.Message;
                TryBackupCorruptFile();
                return new AppSettings();
            }
            catch (IOException ex)
            {
                LastLoadError = ex.Message;
                return new AppSettings();
            }
            catch (UnauthorizedAccessException ex)
            {
                LastLoadError = ex.Message;
                return new AppSettings();
            }
        }

        /// <summary>
        /// Returns and clears <see cref="LastLoadError"/> so a startup load failure is reported once.
        /// </summary>
        /// <returns>The error message if the last load failed; otherwise <see langword="null"/>.</returns>
        public string? ConsumeLoadError()
        {
            string? error = LastLoadError;
            LastLoadError = null;
            return error;
        }

        /// <summary>
        /// Saves the settings to disk.
        /// </summary>
        /// <param name="settings">The settings to save.</param>
        /// <param name="errorMessage">The error message if saving failed; otherwise <see langword="null"/>.</param>
        /// <returns><see langword="true"/> if the settings were saved; <see langword="false"/> if an I/O or permission error occurred.</returns>
        public bool SaveSettings(AppSettings settings, out string? errorMessage)
        {
            try
            {
                string json = JsonSerializer.Serialize(settings, _jsonOptions);
                File.WriteAllText(_settingsFilePath, json);
                errorMessage = null;
                return true;
            }
            catch (IOException ex)
            {
                errorMessage = ex.Message;
                return false;
            }
            catch (UnauthorizedAccessException ex)
            {
                errorMessage = ex.Message;
                return false;
            }
            catch (JsonException ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        private void TryBackupCorruptFile()
        {
            try
            {
                File.Copy(_settingsFilePath, $"{_settingsFilePath}.corrupt", overwrite: true);
            }
            catch (IOException)
            {
                // Best-effort backup; ignore I/O failures so default settings can still be loaded.
            }
            catch (UnauthorizedAccessException)
            {
                // Best-effort backup; ignore permission failures so default settings can still be loaded.
            }
        }
    }
}
