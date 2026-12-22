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
using System.IO;
using System.Threading.Tasks;

namespace At.luki0606.ClassPulse
{
    /// <summary>
    /// Application root. Composes the dependency injection container, applies stored settings, prepares the database and opens the main window.
    /// </summary>
    [ExcludeFromCodeCoverage]
    public partial class App : Application
    {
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
                // InitializeAsync shows load errors itself and does not throw them.
                desktop.MainWindow.Opened += async (_, _) => await mainViewModel.InitializeAsync();
            }

            base.OnFrameworkInitializationCompleted();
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

            System.Globalization.CultureInfo culture = new(settings.Language);
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
            ClassPulse.Resources.Resources.Culture = culture;
        }

        private void OnUiThreadUnhandledException(object? sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            _ = ShowErrorDialog(ClassPulse.Resources.Resources.Dialog_UiThreadError_Title, e.Exception);
        }

        private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            Dispatcher.UIThread.Post(() =>
            {
                _ = ShowErrorDialog(ClassPulse.Resources.Resources.Dialog_AsyncTaskError_Title, e.Exception.InnerException ?? e.Exception);
            });
        }

        private void OnAppDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                Dispatcher.UIThread.Post(() =>
                {
                    _ = ShowErrorDialog(ClassPulse.Resources.Resources.Dialog_FatalApplicationError_Title, ex);
                });
            }
        }

        // Uses the dialog service, which closes the dialog when its button raises OnCloseRequested.
        // Before the service provider exists, or without a main window, nothing is shown.
        private async Task ShowErrorDialog(string title, Exception ex)
        {
            if (Services?.GetService<IDialogService>() is IDialogService dialogService)
            {
                await dialogService.ShowMessageAsync(
                    $"⚠️ {title}",
                    $"{ClassPulse.Resources.Resources.General_ExceptionHasOccured}\n\n{ex.Message}");
            }
        }
    }
}
