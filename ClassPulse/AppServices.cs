using At.luki0606.ClassPulse.Data;
using At.luki0606.ClassPulse.Services;
using At.luki0606.ClassPulse.ViewModels;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;

namespace At.luki0606.ClassPulse
{
    /// <summary>
    /// Composes the application's dependency injection container.
    /// </summary>
    public static class AppServices
    {
        /// <summary>
        /// Registers all services and view models and builds the provider with scope validation.
        /// </summary>
        /// <remarks>
        /// Services get a short-lived <see cref="AppDbContext"/> for each operation from <see cref="IDbContextFactory{TContext}"/>,
        /// so no context is resolved from the root provider. Validation makes a lifetime mismatch fail when the provider is built.
        /// </remarks>
        /// <param name="databasePath">The path of the SQLite database file.</param>
        /// <returns>The root service provider.</returns>
        public static ServiceProvider Build(string databasePath)
        {
            ServiceCollection services = new();

            string connectionString = new SqliteConnectionStringBuilder { DataSource = databasePath }.ToString();
            services.AddDbContextFactory<AppDbContext>(options => options.UseSqlite(connectionString));

            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<IClassService, ClassService>();
            services.AddSingleton<IAssessmentService, AssessmentService>();
            services.AddSingleton<IDialogService, AvaloniaDialogService>();
            services.AddSingleton<ISettingsService, SettingsService>();
            services.AddSingleton<IThemeService, AvaloniaThemeService>();
            services.AddSingleton<IUpdateCheckService, UpdateCheckService>();
            services.AddSingleton<INavigationService>(provider => new NavigationService(provider.GetRequiredService<MainWindowViewModel>));

            services.AddTransient<HomeViewModel>();
            services.AddTransient<SettingsViewModel>();
            services.AddSingleton<MainWindowViewModel>();

            return services.BuildServiceProvider(new ServiceProviderOptions
            {
                ValidateScopes = true,
                ValidateOnBuild = true,
            });
        }
    }
}
