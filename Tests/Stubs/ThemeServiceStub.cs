using At.luki0606.ClassPulse.Services;

namespace At.luki0606.ClassPulse.Tests.Stubs
{
    internal sealed class ThemeServiceStub : IThemeService
    {
        public string CurrentTheme { get; private set; } = "System";

        public List<string> AppliedThemes { get; } = [];

        public void ApplyTheme(string theme)
        {
            CurrentTheme = theme;
            AppliedThemes.Add(theme);
        }
    }
}
