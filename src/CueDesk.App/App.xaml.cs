using System.Windows;
using CueDesk.App.Services;
using CueDesk.App.ViewModels;
using CueDesk.App.Views;
using CueDesk.Core.Configuration;
using CueDesk.Core.Storage;
using CueDesk.Platform;

namespace CueDesk.App;

public partial class App : System.Windows.Application
{
    private SingleInstanceGuard? _singleInstance;
    private TrayService? _trayService;
    private ShortcutService? _shortcutService;
    private MainWindow? _mainWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstance = new SingleInstanceGuard();
        if (!_singleInstance.IsPrimaryInstance)
        {
            _singleInstance.SignalExistingInstance();
            Shutdown();
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(
                $"CueDesk encountered an unexpected error:\n\n{args.Exception.Message}",
                "CueDesk Error",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            args.Handled = true;
        };

        var storage = new JsonStorageService();
        var configService = new ConfigurationService(storage);
        var monitorService = new MultiMonitorService();
        var privacyService = new PrivacyService();
        var startupService = new StartupService();
        var themeService = new ThemeService();
        _trayService = new TrayService();
        _shortcutService = new ShortcutService();

        var vm = new MainViewModel(storage, configService, monitorService, startupService, themeService)
        {
            IsPrivateModeActive = configService.Current.Privacy.PrivateScreenModeEnabled &&
                                  PrivacyService.IsExcludeFromCaptureSupported()
        };

        bool startMinimized = e.Args.Contains("--minimized", StringComparer.OrdinalIgnoreCase)
                              || configService.Current.General.StartMinimizedToTray;

        SplashWindow? splash = null;
        if (!startMinimized && configService.Current.General.ShowSplashScreen)
        {
            splash = new SplashWindow();
            splash.Show();
        }

        _mainWindow = new MainWindow(vm, privacyService, monitorService, _trayService, _shortcutService);
        MainWindow = _mainWindow;

        _singleInstance.SecondInstanceActivated += () => _mainWindow.RestoreFromTray();

        if (splash is not null)
            await Task.Delay(850);

        if (!startMinimized)
            _mainWindow.Show();
        else
            _trayService.ShowBalloon("CueDesk", "CueDesk is running in the system tray.");

        splash?.Close();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _shortcutService?.Dispose();
        _trayService?.Dispose();
        _singleInstance?.Dispose();
        base.OnExit(e);
    }
}
