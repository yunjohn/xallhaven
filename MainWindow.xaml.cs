using System.ComponentModel;
using System.Drawing;
using System.Windows;
using Wallhaven.Desktop.Services;
using Wallhaven.Desktop.ViewModels;
using Forms = System.Windows.Forms;

namespace Wallhaven.Desktop;

public partial class MainWindow : Window
{
    private readonly Forms.NotifyIcon _notifyIcon;
    private bool _allowExit;

    public MainWindow()
    {
        InitializeComponent();

        var settingsStore = new SettingsStore();
        var wallpaperService = new WallpaperService();
        var apiClient = new WallhavenApiClient();
        var autoStartService = new AutoStartService();

        var viewModel = new MainWindowViewModel(
            apiClient,
            wallpaperService,
            settingsStore,
            autoStartService,
            Environment.ProcessPath ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName ?? string.Empty);

        DataContext = viewModel;

        _notifyIcon = BuildNotifyIcon(viewModel);
        StateChanged += OnStateChanged;
        Closing += OnClosing;

        if (Environment.GetCommandLineArgs().Any(x => string.Equals(x, "--tray", StringComparison.OrdinalIgnoreCase)))
        {
            Hide();
            ShowInTaskbar = false;
            WindowState = WindowState.Minimized;
        }
    }

    private Forms.NotifyIcon BuildNotifyIcon(MainWindowViewModel viewModel)
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("显示主窗口", null, (_, _) => ShowFromTray());
        menu.Items.Add("立即换一张", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.RotateNowCommand.Execute(null)));
        menu.Items.Add("快速收藏当前壁纸", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.QuickFavoriteCommand.Execute(null)));
        menu.Items.Add("切换自动轮换", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.ToggleAutoRotateCommand.Execute(null)));
        menu.Items.Add("暂停 / 恢复轮换", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.TogglePauseRotationCommand.Execute(null)));
        var multiMonitorMenu = new Forms.ToolStripMenuItem("多显示器模式");
        multiMonitorMenu.DropDownItems.Add("单屏 / 指定屏幕", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedMultiMonitorMode = "single"));
        multiMonitorMenu.DropDownItems.Add("全部显示器同图", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedMultiMonitorMode = "all_same"));
        multiMonitorMenu.DropDownItems.Add("全部显示器不同图", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedMultiMonitorMode = "all_different"));
        menu.Items.Add(multiMonitorMenu);
        var rotationSourceMenu = new Forms.ToolStripMenuItem("轮换来源");
        rotationSourceMenu.DropDownItems.Add("搜索结果", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedRotationSource = "search"));
        rotationSourceMenu.DropDownItems.Add("收藏夹", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedRotationSource = "favorites"));
        rotationSourceMenu.DropDownItems.Add("历史记录", null, (_, _) => Dispatcher.InvokeAsync(() => viewModel.SelectedRotationSource = "history"));
        menu.Items.Add(rotationSourceMenu);
        menu.Items.Add("退出", null, (_, _) => ExitApplication());

        var notifyIcon = new Forms.NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "Wallhaven Desktop",
            ContextMenuStrip = menu
        };

        notifyIcon.DoubleClick += (_, _) => ShowFromTray();
        return notifyIcon;
    }

    private void OnStateChanged(object? sender, EventArgs e)
    {
        if (WindowState != WindowState.Minimized)
        {
            return;
        }

        Hide();
        ShowInTaskbar = false;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_allowExit)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            return;
        }

        e.Cancel = true;
        Hide();
        ShowInTaskbar = false;
    }

    private void ShowFromTray()
    {
        Show();
        ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        Activate();
    }

    private void ExitApplication()
    {
        _allowExit = true;
        Close();
    }
}
