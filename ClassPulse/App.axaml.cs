using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels;
using At.luki0606.ClassPulse.Views;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse
{
    /// <summary>
    /// Application root. Composes the dependency injection container, applies stored settings, prepares the database and opens the main window.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public partial class App : Application
    {
        private int _isShowingErrorDialog;

        /// <summary>
        /// Gets the root service provider, or <see langword="null"/> before framework initialization has completed.
        /// </summary>
        public IServiceProvider? Services { get; private set; }

        /// <inheritdoc/>
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }

        /// <summary>
        /// Registers global exception handlers, builds the service provider, applies settings, updates the database schema and shows the main window.
        /// </summary>
        public override void OnFrameworkInitializationCompleted()
        {
            Dispatcher.UIThread.UnhandledException += OnUiThreadUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            AppDomain.CurrentDomain.UnhandledException += OnAppDomainUnhandledException;

            Services = AppServices.Build(Path.Combine(Utils.GetAppdataFolderPath(), "classpulse.db"));

            SettingsService settingsService = Services.GetRequiredService<SettingsService>();
            ApplySettings(settingsService.LoadSettings());

            using (AppDbContext dbContext = Services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContext())
            {
                DatabaseSchemaUpdater.EnsureCreatedAndUpToDate(dbContext);
            }

            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                MainWindowViewModel mainViewModel = Services.GetRequiredService<MainWindowViewModel>();
                desktop.MainWindow = new MainWindow
                {
                    DataContext = mainViewModel,
                };

                // This method is synchronous, so the start page loads once the window has opened.
                // InitializeMainWindowAsync handles unexpected exceptions without using async void.
                desktop.MainWindow.Opened += (_, _) => _ = InitializeMainWindowAsync(mainViewModel);
                desktop.Exit += (_, _) => (Services as IDisposable)?.Dispose();
            }

            base.OnFrameworkInitializationCompleted();
        }

        private async Task InitializeMainWindowAsync(MainWindowViewModel mainViewModel)
        {
            try
            {
                await mainViewModel.InitializeAsync();
            }
            catch (Exception ex)
            {
                await ShowErrorDialogAsync(ClassPulse.Resources.Resources.Dialog_UiThreadError_Title, ex);
            }
        }

        private static void ApplySettings(AppSettings settings)
        {
            if (Application.Current != null)
            {
                Application.Current.RequestedThemeVariant = settings.Theme switch
                {
                    "Dark" => Avalonia.Styling.ThemeVariant.Dark,
                    "Light" => Avalonia.Styling.ThemeVariant.Light,
                    _ => Avalonia.Styling.ThemeVariant.Default
                };
            }

            CultureInfo culture = ResolveCulture(settings.Language);
            CultureInfo.DefaultThreadCurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            ClassPulse.Resources.Resources.Culture = culture;
        }

        private static CultureInfo ResolveCulture(string? language)
        {
            if (!string.IsNullOrWhiteSpace(language))
            {
                try
                {
                    return CultureInfo.GetCultureInfo(language.Trim());
                }
                catch (CultureNotFoundException)
                {
                    // Fall back to default English culture when settings contain an invalid tag.
                }
            }

            return CultureInfo.GetCultureInfo("en");
        }

        private void OnUiThreadUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
        {
            if (e.Exception is OutOfMemoryException or StackOverflowException
                || Volatile.Read(ref _isShowingErrorDialog) != 0)
            {
                return;
            }

            e.Handled = true;
            _ = ShowErrorDialogAsync(ClassPulse.Resources.Resources.Dialog_UiThreadError_Title, e.Exception);
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            Dispatcher.UIThread.Post(() =>
            {
                _ = ShowErrorDialogAsync(ClassPulse.Resources.Resources.Dialog_AsyncTaskError_Title, e.Exception.InnerException ?? e.Exception);
            });
        }

        private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (!e.IsTerminating && e.ExceptionObject is Exception ex)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    _ = ShowErrorDialogAsync(ClassPulse.Resources.Resources.Dialog_FatalApplicationError_Title, ex);
                });
            }
        }

        // Uses the dialog service, which closes the dialog when its button raises OnCloseRequested.
        // Before the service provider exists, or without a main window, nothing is shown.
        private async Task ShowErrorDialogAsync(string title, Exception ex)
        {
            if (Interlocked.Exchange(ref _isShowingErrorDialog, 1) != 0)
            {
                return;
            }

            try
            {
                if (Services?.GetService<IDialogService>() is IDialogService dialogService)
                {
                    await dialogService.ShowMessageAsync(
                        $"⚠️ {title}",
                        $"{ClassPulse.Resources.Resources.General_ExceptionHasOccured}\n\n{ex.Message}");
                }
            }
            catch (Exception)
            {
                // Best-effort error dialog; avoid recursive unobserved task exceptions.
            }
            finally
            {
                Interlocked.Exchange(ref _isShowingErrorDialog, 0);
            }
        }
    }
}
