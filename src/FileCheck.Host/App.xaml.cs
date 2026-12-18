using System.IO;
using System.Windows;
using System.Windows.Threading;
using FileCheck.App;

namespace FileCheck.Host;

/// <summary>
/// Минимальная оболочка для автономного запуска компонента FileCheck.
/// В CheckControl эту роль выполняет собственная точка входа приложения.
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += (_, args) =>
        {
            MessageBox.Show(
                "Непредвиденная ошибка:\n" + args.Exception.Message,
                "FileCheck",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        try
        {
            var options = new FileCheckOptions
            {
                DatabasePath = FileCheckOptions.DefaultDatabasePath,
                SamplesDirectory = Path.Combine(AppContext.BaseDirectory, "Samples"),
                EnsureDatabaseCreated = true,
                SeedDemoOnFirstRun = true
            };

            var view = FileCheckBootstrapper.CreateView(options);
            var window = new Window
            {
                Title = "FileCheck — проверка файлов фискальных чеков",
                Width = 1480,
                Height = 900,
                MinWidth = 1280,
                MinHeight = 740,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Content = view
            };

            MainWindow = window;
            window.Show();

            // Служебный режим для дымового теста: открыть окно, убедиться, что данные загружены,
            // и закрыться. Код возврата: 0 — успех, 2 — данные не загружены, 1 — ошибка запуска.
            if (e.Args.Any(arg => string.Equals(arg, "--self-test", StringComparison.OrdinalIgnoreCase)))
            {
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                timer.Tick += (_, _) =>
                {
                    timer.Stop();
                    var ok = view.ViewModel.Runs.Count > 0
                             && view.ViewModel.Profiles.Count >= 2
                             && view.ViewModel.SchemaTables.Count == 4;
                    Shutdown(ok ? 0 : 2);
                };
                timer.Start();
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось запустить приложение:\n" + ex,
                "FileCheck",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
