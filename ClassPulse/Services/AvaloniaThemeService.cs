using Avalonia;
using Avalonia.Styling;

namespace At.luki0606.ClassPulse.Services
{
    /// <summary>
    /// <see cref="IThemeService"/> implementation that updates Avalonia's requested theme variant.
    /// </summary>
    public class AvaloniaThemeService : IThemeService
    {
        /// <inheritdoc/>
        public string CurrentTheme
        {
            get
            {
                ThemeVariant? variant = Application.Current?.RequestedThemeVariant;
                if (variant == ThemeVariant.Dark)
                {
                    return "Dark";
                }

                if (variant == ThemeVariant.Light)
                {
                    return "Light";
                }

                return "System";
            }
        }

        /// <inheritdoc/>
        public void ApplyTheme(string theme)
        {
            if (Application.Current is null)
            {
                return;
            }

            Application.Current.RequestedThemeVariant = theme switch
            {
                "Dark" => ThemeVariant.Dark,
                "Light" => ThemeVariant.Light,
                _ => ThemeVariant.Default
            };
        }
    }
}
