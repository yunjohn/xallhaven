using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows.Threading;
using Wallhaven.Desktop.Models;
using Wallhaven.Desktop.Services;

namespace Wallhaven.Desktop.ViewModels;

public sealed class MainWindowViewModel : ObservableObject
{
    private const int MaxHistoryItems = 24;

    private readonly WallhavenApiClient _apiClient;
    private readonly WallpaperService _wallpaperService;
    private readonly SettingsStore _settingsStore;
    private readonly AutoStartService _autoStartService;
    private readonly string _executablePath;
    private readonly DispatcherTimer _rotationTimer;

    private WallpaperItemViewModel? _selectedWallpaper;
    private SavedWallpaperViewModel? _selectedFavorite;
    private SavedWallpaperViewModel? _selectedHistory;
    private string _searchQuery = "landscape";
    private string _apiKey = string.Empty;
    private string _statusMessage = "就绪";
    private string _selectedSorting = "toplist";
    private string _selectedCategory = "general";
    private string _selectedPurity = "sfw";
    private string _includeTags = string.Empty;
    private string _excludeTags = string.Empty;
    private string _selectedAtLeastResolution = "1920x1080";
    private string _selectedColor = string.Empty;
    private string _resultSummary = "结果";
    private int _currentPage = 1;
    private int _lastPage = 1;
    private int _totalResults;
    private bool _autoRotateEnabled;
    private bool _rotationPaused;
    private int _selectedAutoRotateMinutes = 30;
    private bool _startOnBoot;
    private MonitorInfo? _selectedMonitor;
    private string _selectedRotationSource = "search";
    private string _selectedMultiMonitorMode = "single";

    public MainWindowViewModel(
        WallhavenApiClient apiClient,
        WallpaperService wallpaperService,
        SettingsStore settingsStore,
        AutoStartService autoStartService,
        string executablePath)
    {
        _apiClient = apiClient;
        _wallpaperService = wallpaperService;
        _settingsStore = settingsStore;
        _autoStartService = autoStartService;
        _executablePath = executablePath;
        _rotationTimer = new DispatcherTimer();
        _rotationTimer.Tick += async (_, _) => await RotateWallpaperAsync();

        Wallpapers = new ObservableCollection<WallpaperItemViewModel>();
        Favorites = new ObservableCollection<SavedWallpaperViewModel>();
        History = new ObservableCollection<SavedWallpaperViewModel>();
        Monitors = new ObservableCollection<MonitorInfo>();

        SortingOptions = new[] { "toplist", "date_added", "views", "favorites", "random" };
        CategoryOptions = new[] { "general", "anime", "people" };
        PurityOptions = new[] { "sfw", "sketchy", "nsfw" };
        ResolutionOptions = new[] { string.Empty, "1920x1080", "2560x1440", "3440x1440", "3840x2160" };
        ColorOptions = new[] { string.Empty, "cc0000", "993399", "0066cc", "669900", "ff6600", "ffff00", "424153" };
        AutoRotateMinuteOptions = new[] { 5, 15, 30, 60, 180 };
        RotationSourceOptions = new[] { "search", "favorites", "history" };
        MultiMonitorModeOptions = new[] { "single", "all_same", "all_different" };

        SearchCommand = new AsyncRelayCommand(StartNewSearchAsync);
        NextPageCommand = new AsyncRelayCommand(NextPageAsync, () => CurrentPage < LastPage);
        PreviousPageCommand = new AsyncRelayCommand(PreviousPageAsync, () => CurrentPage > 1);
        SaveApiKeyCommand = new AsyncRelayCommand(() => SaveSettingsAsync());
        ValidateApiKeyCommand = new AsyncRelayCommand(ValidateApiKeyAsync);
        ApplyWallpaperCommand = new AsyncRelayCommand(ApplyWallpaperAsync, () => SelectedWallpaper is not null);
        DownloadCommand = new AsyncRelayCommand(DownloadSelectedAsync, () => SelectedWallpaper is not null);
        ToggleFavoriteCommand = new AsyncRelayCommand(ToggleFavoriteAsync, () => SelectedWallpaper is not null);
        ToggleAutoRotateCommand = new AsyncRelayCommand(ToggleAutoRotateAsync);
        TogglePauseRotationCommand = new AsyncRelayCommand(TogglePauseRotationAsync);
        ToggleStartOnBootCommand = new AsyncRelayCommand(ToggleStartOnBootAsync);
        RotateNowCommand = new AsyncRelayCommand(RotateWallpaperAsync);
        QuickFavoriteCommand = new AsyncRelayCommand(ToggleFavoriteAsync, () => SelectedWallpaper is not null);
        OpenFavoriteCommand = new RelayCommand(OpenSelectedFavorite, () => SelectedFavorite is not null);
        OpenHistoryCommand = new RelayCommand(OpenSelectedHistory, () => SelectedHistory is not null);
        OpenInBrowserCommand = new RelayCommand(OpenInBrowser, () => SelectedWallpaper is not null);

        _ = InitializeAsync();
    }

    public ObservableCollection<WallpaperItemViewModel> Wallpapers { get; }
    public ObservableCollection<SavedWallpaperViewModel> Favorites { get; }
    public ObservableCollection<SavedWallpaperViewModel> History { get; }
    public ObservableCollection<MonitorInfo> Monitors { get; }

    public IReadOnlyList<string> SortingOptions { get; }
    public IReadOnlyList<string> CategoryOptions { get; }
    public IReadOnlyList<string> PurityOptions { get; }
    public IReadOnlyList<string> ResolutionOptions { get; }
    public IReadOnlyList<string> ColorOptions { get; }
    public IReadOnlyList<int> AutoRotateMinuteOptions { get; }
    public IReadOnlyList<string> RotationSourceOptions { get; }
    public IReadOnlyList<string> MultiMonitorModeOptions { get; }

    public AsyncRelayCommand SearchCommand { get; }
    public AsyncRelayCommand NextPageCommand { get; }
    public AsyncRelayCommand PreviousPageCommand { get; }
    public AsyncRelayCommand SaveApiKeyCommand { get; }
    public AsyncRelayCommand ValidateApiKeyCommand { get; }
    public AsyncRelayCommand ApplyWallpaperCommand { get; }
    public AsyncRelayCommand DownloadCommand { get; }
    public AsyncRelayCommand ToggleFavoriteCommand { get; }
    public AsyncRelayCommand ToggleAutoRotateCommand { get; }
    public AsyncRelayCommand TogglePauseRotationCommand { get; }
    public AsyncRelayCommand ToggleStartOnBootCommand { get; }
    public AsyncRelayCommand RotateNowCommand { get; }
    public AsyncRelayCommand QuickFavoriteCommand { get; }
    public RelayCommand OpenFavoriteCommand { get; }
    public RelayCommand OpenHistoryCommand { get; }
    public RelayCommand OpenInBrowserCommand { get; }

    public string SearchQuery
    {
        get => _searchQuery;
        set => SetProperty(ref _searchQuery, value);
    }

    public string ApiKey
    {
        get => _apiKey;
        set => SetProperty(ref _apiKey, value);
    }

    public string SelectedSorting
    {
        get => _selectedSorting;
        set => SetProperty(ref _selectedSorting, value);
    }

    public string SelectedCategory
    {
        get => _selectedCategory;
        set => SetProperty(ref _selectedCategory, value);
    }

    public string SelectedPurity
    {
        get => _selectedPurity;
        set => SetProperty(ref _selectedPurity, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public string IncludeTags
    {
        get => _includeTags;
        set => SetProperty(ref _includeTags, value);
    }

    public string ExcludeTags
    {
        get => _excludeTags;
        set => SetProperty(ref _excludeTags, value);
    }

    public string SelectedAtLeastResolution
    {
        get => _selectedAtLeastResolution;
        set => SetProperty(ref _selectedAtLeastResolution, value);
    }

    public string SelectedColor
    {
        get => _selectedColor;
        set => SetProperty(ref _selectedColor, value);
    }

    public string ResultSummary
    {
        get => _resultSummary;
        set => SetProperty(ref _resultSummary, value);
    }

    public bool AutoRotateEnabled
    {
        get => _autoRotateEnabled;
        set
        {
            if (!SetProperty(ref _autoRotateEnabled, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(AutoRotateStatusText));
        }
    }

    public int SelectedAutoRotateMinutes
    {
        get => _selectedAutoRotateMinutes;
        set
        {
            if (!SetProperty(ref _selectedAutoRotateMinutes, value))
            {
                return;
            }

            ConfigureRotationTimer();
            RaisePropertyChanged(nameof(AutoRotateStatusText));
        }
    }

    public bool StartOnBoot
    {
        get => _startOnBoot;
        set => SetProperty(ref _startOnBoot, value);
    }

    public bool RotationPaused
    {
        get => _rotationPaused;
        set
        {
            if (!SetProperty(ref _rotationPaused, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(AutoRotateStatusText));
            RaisePropertyChanged(nameof(PauseRotationButtonText));
        }
    }

    public MonitorInfo? SelectedMonitor
    {
        get => _selectedMonitor;
        set
        {
            if (!SetProperty(ref _selectedMonitor, value))
            {
                return;
            }

            _ = SaveSettingsAsync(updateStatus: false);
        }
    }

    public string SelectedRotationSource
    {
        get => _selectedRotationSource;
        set
        {
            if (!SetProperty(ref _selectedRotationSource, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(RotationSourceDisplay));
            _ = SaveSettingsAsync(updateStatus: false);
        }
    }

    public string SelectedMultiMonitorMode
    {
        get => _selectedMultiMonitorMode;
        set
        {
            if (!SetProperty(ref _selectedMultiMonitorMode, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(MultiMonitorModeDisplay));
            _ = SaveSettingsAsync(updateStatus: false);
        }
    }

    public int CurrentPage
    {
        get => _currentPage;
        set
        {
            if (!SetProperty(ref _currentPage, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(PageSummary));
            PreviousPageCommand.NotifyCanExecuteChanged();
            NextPageCommand.NotifyCanExecuteChanged();
        }
    }

    public int LastPage
    {
        get => _lastPage;
        set
        {
            if (!SetProperty(ref _lastPage, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(PageSummary));
            NextPageCommand.NotifyCanExecuteChanged();
        }
    }

    public int TotalResults
    {
        get => _totalResults;
        set => SetProperty(ref _totalResults, value);
    }

    public string PageSummary => $"第 {CurrentPage}/{LastPage} 页";

    public WallpaperItemViewModel? SelectedWallpaper
    {
        get => _selectedWallpaper;
        set
        {
            if (!SetProperty(ref _selectedWallpaper, value))
            {
                return;
            }

            RaisePropertyChanged(nameof(HasSelection));
            RaisePropertyChanged(nameof(IsSelectedWallpaperFavorite));
            RaisePropertyChanged(nameof(FavoriteButtonText));
            ApplyWallpaperCommand.NotifyCanExecuteChanged();
            DownloadCommand.NotifyCanExecuteChanged();
            ToggleFavoriteCommand.NotifyCanExecuteChanged();
            QuickFavoriteCommand.NotifyCanExecuteChanged();
            OpenInBrowserCommand.NotifyCanExecuteChanged();
        }
    }

    public SavedWallpaperViewModel? SelectedFavorite
    {
        get => _selectedFavorite;
        set
        {
            if (!SetProperty(ref _selectedFavorite, value))
            {
                return;
            }

            OpenFavoriteCommand.NotifyCanExecuteChanged();
        }
    }

    public SavedWallpaperViewModel? SelectedHistory
    {
        get => _selectedHistory;
        set
        {
            if (!SetProperty(ref _selectedHistory, value))
            {
                return;
            }

            OpenHistoryCommand.NotifyCanExecuteChanged();
        }
    }

    public bool HasSelection => SelectedWallpaper is not null;

    public bool IsSelectedWallpaperFavorite =>
        SelectedWallpaper is not null && Favorites.Any(x => x.Id == SelectedWallpaper.Id);

    public string FavoriteButtonText => IsSelectedWallpaperFavorite ? "取消收藏" : "加入收藏";
    public string AutoRotateStatusText =>
        !AutoRotateEnabled ? "自动轮换已关闭"
        : RotationPaused ? $"自动轮换已暂停 · 原间隔 {SelectedAutoRotateMinutes} 分钟"
        : $"自动轮换已开启 · 每 {SelectedAutoRotateMinutes} 分钟";
    public string RotationSourceDisplay => $"轮换来源：{SelectedRotationSource}";
    public string MultiMonitorModeDisplay => $"多显示器模式：{SelectedMultiMonitorMode}";
    public string PauseRotationButtonText => RotationPaused ? "恢复轮换" : "暂停轮换";

    private async Task InitializeAsync()
    {
        var settings = await _settingsStore.LoadAsync();
        ReplaceMonitors(_wallpaperService.GetMonitors());
        SearchQuery = settings.LastQuery;
        ApiKey = _settingsStore.Unprotect(settings.ApiKeyEncrypted);
        SelectedSorting = settings.LastSorting;
        SelectedCategory = settings.LastCategory;
        SelectedPurity = settings.LastPurity;
        IncludeTags = settings.LastIncludeTags;
        ExcludeTags = settings.LastExcludeTags;
        SelectedAtLeastResolution = settings.LastAtLeastResolution;
        SelectedColor = settings.LastColor;
        AutoRotateEnabled = settings.AutoRotateEnabled;
        RotationPaused = false;
        SelectedAutoRotateMinutes = settings.AutoRotateMinutes <= 0 ? 30 : settings.AutoRotateMinutes;
        SelectedRotationSource = string.IsNullOrWhiteSpace(settings.RotationSource) ? "search" : settings.RotationSource;
        SelectedMultiMonitorMode = string.IsNullOrWhiteSpace(settings.MultiMonitorMode) ? "single" : settings.MultiMonitorMode;
        CurrentPage = settings.LastPage <= 0 ? 1 : settings.LastPage;
        StartOnBoot = settings.StartOnBoot || _autoStartService.IsEnabled();
        SelectedMonitor = Monitors.FirstOrDefault(x => x.Id == settings.TargetMonitorId)
                          ?? Monitors.FirstOrDefault();

        ReplaceSavedCollection(Favorites, settings.Favorites);
        ReplaceSavedCollection(History, settings.History);
        ConfigureRotationTimer();

        await SearchAsync();
    }

    private async Task SearchAsync()
    {
        try
        {
            StatusMessage = "正在从 Wallhaven 拉取壁纸...";

            var result = await _apiClient.SearchAsync(new SearchOptions
            {
                Query = SearchQuery,
                Sorting = SelectedSorting,
                Category = SelectedCategory,
                Purity = SelectedPurity,
                IncludeTags = IncludeTags,
                ExcludeTags = ExcludeTags,
                AtLeastResolution = SelectedAtLeastResolution,
                Color = SelectedColor,
                Page = CurrentPage,
                ApiKey = ApiKey
            });

            Wallpapers.Clear();
            foreach (var item in result.Data.Select(x => new WallpaperItemViewModel(x)))
            {
                Wallpapers.Add(item);
            }

            SelectedWallpaper = Wallpapers.FirstOrDefault();
            TotalResults = result.Meta.Total;
            CurrentPage = result.Meta.CurrentPage <= 0 ? CurrentPage : result.Meta.CurrentPage;
            LastPage = result.Meta.LastPage <= 0 ? 1 : result.Meta.LastPage;
            ResultSummary = $"{result.Meta.Query} · {SelectedCategory} / {SelectedPurity} · 共 {result.Meta.Total} 张";
            StatusMessage = $"已加载 {Wallpapers.Count} 张壁纸";

            await SaveSettingsAsync(updateStatus: false);
        }
        catch (Exception ex)
        {
            StatusMessage = $"搜索失败：{ex.Message}";
        }
    }

    private async Task StartNewSearchAsync()
    {
        CurrentPage = 1;
        await SearchAsync();
    }

    private async Task NextPageAsync()
    {
        if (CurrentPage >= LastPage)
        {
            return;
        }

        CurrentPage++;
        await SearchAsync();
    }

    private async Task PreviousPageAsync()
    {
        if (CurrentPage <= 1)
        {
            return;
        }

        CurrentPage--;
        await SearchAsync();
    }

    private async Task SaveSettingsAsync(bool updateStatus = true)
    {
        var settings = new AppSettings
        {
            ApiKeyEncrypted = _settingsStore.Protect(ApiKey.Trim()),
            LastQuery = SearchQuery.Trim(),
            LastSorting = SelectedSorting.Trim(),
            LastCategory = SelectedCategory.Trim(),
            LastPurity = SelectedPurity.Trim(),
            LastIncludeTags = IncludeTags.Trim(),
            LastExcludeTags = ExcludeTags.Trim(),
            LastAtLeastResolution = SelectedAtLeastResolution.Trim(),
            LastColor = SelectedColor.Trim(),
            AutoRotateEnabled = AutoRotateEnabled,
            AutoRotateMinutes = SelectedAutoRotateMinutes,
            StartOnBoot = StartOnBoot,
            TargetMonitorId = SelectedMonitor?.Id ?? WallpaperService.AllDisplaysId,
            RotationSource = SelectedRotationSource,
            MultiMonitorMode = SelectedMultiMonitorMode,
            LastPage = CurrentPage,
            Favorites = Favorites.Select(x => x.Model).ToList(),
            History = History.Select(x => x.Model).ToList()
        };

        await _settingsStore.SaveAsync(settings);
        if (updateStatus)
        {
            StatusMessage = "本地设置已保存";
        }
    }

    private async Task ValidateApiKeyAsync()
    {
        try
        {
            StatusMessage = "正在验证 API Key...";
            var valid = await _apiClient.ValidateApiKeyAsync(ApiKey);
            StatusMessage = valid ? "API Key 有效，可以访问授权接口。" : "API Key 无效，或当前没有授权。";
        }
        catch (Exception ex)
        {
            StatusMessage = $"验证失败：{ex.Message}";
        }
    }

    private async Task ApplyWallpaperAsync()
    {
        if (SelectedWallpaper is null)
        {
            return;
        }

        try
        {
            StatusMessage = "正在下载原图并设置壁纸...";
            await ApplyWallpaperByModeAsync(SelectedWallpaper);
            AddToHistory(SelectedWallpaper);
            StatusMessage = BuildApplyStatus();
        }
        catch (Exception ex)
        {
            StatusMessage = $"设置壁纸失败：{ex.Message}";
        }
    }

    private async Task DownloadSelectedAsync()
    {
        if (SelectedWallpaper is null)
        {
            return;
        }

        try
        {
            StatusMessage = "正在下载原图...";
            var file = await _wallpaperService.DownloadAsync(SelectedWallpaper.DownloadUrl, SelectedWallpaper.Id);
            AddToHistory(SelectedWallpaper);
            StatusMessage = $"下载完成：{file}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"下载失败：{ex.Message}";
        }
    }

    private async Task ToggleFavoriteAsync()
    {
        if (SelectedWallpaper is null)
        {
            return;
        }

        var existing = Favorites.FirstOrDefault(x => x.Id == SelectedWallpaper.Id);
        if (existing is not null)
        {
            Favorites.Remove(existing);
            StatusMessage = $"已取消收藏 {existing.Id}";
        }
        else
        {
            Favorites.Insert(0, new SavedWallpaperViewModel(SelectedWallpaper.ToSavedWallpaper()));
            StatusMessage = $"已收藏 {SelectedWallpaper.Id}";
        }

        RaisePropertyChanged(nameof(IsSelectedWallpaperFavorite));
        RaisePropertyChanged(nameof(FavoriteButtonText));
        await SaveSettingsAsync(updateStatus: false);
    }

    private void OpenSelectedFavorite()
    {
        if (SelectedFavorite is null)
        {
            return;
        }

        SelectSavedWallpaper(SelectedFavorite);
    }

    private void OpenSelectedHistory()
    {
        if (SelectedHistory is null)
        {
            return;
        }

        SelectSavedWallpaper(SelectedHistory);
    }

    private void OpenInBrowser()
    {
        if (SelectedWallpaper is null)
        {
            return;
        }

        AddToHistory(SelectedWallpaper);
        Process.Start(new ProcessStartInfo
        {
            FileName = SelectedWallpaper.PageUrl,
            UseShellExecute = true
        });
    }

    private async Task ToggleAutoRotateAsync()
    {
        AutoRotateEnabled = !AutoRotateEnabled;
        if (!AutoRotateEnabled)
        {
            RotationPaused = false;
        }

        ConfigureRotationTimer();
        await SaveSettingsAsync(updateStatus: false);
        StatusMessage = AutoRotateEnabled
            ? $"自动轮换已开启，每 {SelectedAutoRotateMinutes} 分钟切换一次。"
            : "自动轮换已关闭。";
    }

    private async Task TogglePauseRotationAsync()
    {
        if (!AutoRotateEnabled)
        {
            StatusMessage = "自动轮换当前未开启。";
            return;
        }

        RotationPaused = !RotationPaused;
        ConfigureRotationTimer();
        await SaveSettingsAsync(updateStatus: false);
        StatusMessage = RotationPaused ? "自动轮换已暂停。" : "自动轮换已恢复。";
    }

    private async Task ToggleStartOnBootAsync()
    {
        StartOnBoot = !StartOnBoot;
        _autoStartService.SetEnabled(StartOnBoot, _executablePath);
        await SaveSettingsAsync(updateStatus: false);
        StatusMessage = StartOnBoot ? "已启用开机自启。" : "已关闭开机自启。";
    }

    private async Task RotateWallpaperAsync()
    {
        if (SelectedRotationSource == "search" && Wallpapers.Count == 0)
        {
            await SearchAsync();
        }

        var next = GetNextWallpaperForRotation();
        if (next is null)
        {
            return;
        }

        SelectedWallpaper = next;
        await ApplyWallpaperAsync();
    }

    private void SelectSavedWallpaper(SavedWallpaperViewModel saved)
    {
        var match = Wallpapers.FirstOrDefault(x => x.Id == saved.Id);
        if (match is not null)
        {
            SelectedWallpaper = match;
            return;
        }

        SelectedWallpaper = new WallpaperItemViewModel(new WallpaperSummary
        {
            Id = saved.Model.Id,
            Url = saved.Model.Url,
            Resolution = saved.Model.Resolution,
            Category = saved.Model.Category,
            Purity = saved.Model.Purity,
            Favorites = saved.Model.Favorites,
            Views = saved.Model.Views,
            Source = saved.Model.Source,
            Path = saved.Model.DownloadUrl,
            Thumbs = new WallpaperThumbs
            {
                Large = saved.Model.ThumbnailUrl,
                Original = saved.Model.PreviewUrl,
                Small = saved.Model.ThumbnailUrl
            }
        });
    }

    private void AddToHistory(WallpaperItemViewModel wallpaper)
    {
        var existing = History.FirstOrDefault(x => x.Id == wallpaper.Id);
        if (existing is not null)
        {
            History.Remove(existing);
        }

        History.Insert(0, new SavedWallpaperViewModel(wallpaper.ToSavedWallpaper()));
        while (History.Count > MaxHistoryItems)
        {
            History.RemoveAt(History.Count - 1);
        }

        _ = SaveSettingsAsync(updateStatus: false);
    }

    private static void ReplaceSavedCollection(
        ObservableCollection<SavedWallpaperViewModel> target,
        IEnumerable<SavedWallpaper> source)
    {
        target.Clear();
        foreach (var item in source.Select(x => new SavedWallpaperViewModel(x)))
        {
            target.Add(item);
        }
    }

    private WallpaperItemViewModel? GetNextWallpaperForRotation()
    {
        var source = GetRotationSourceItems();
        if (source.Count == 0)
        {
            return null;
        }

        if (SelectedWallpaper is null)
        {
            return source[0];
        }

        var index = source.FindIndex(x => x.Id == SelectedWallpaper.Id);
        if (index < 0 || index + 1 >= source.Count)
        {
            return source[0];
        }

        return source[index + 1];
    }

    private void ConfigureRotationTimer()
    {
        _rotationTimer.Stop();
        _rotationTimer.Interval = TimeSpan.FromMinutes(Math.Max(1, SelectedAutoRotateMinutes));

        if (AutoRotateEnabled && !RotationPaused)
        {
            _rotationTimer.Start();
        }
    }

    private List<WallpaperItemViewModel> GetRotationSourceItems()
    {
        return SelectedRotationSource switch
        {
            "favorites" => Favorites.Select(ToWallpaperItem).ToList(),
            "history" => History.Select(ToWallpaperItem).ToList(),
            _ => Wallpapers.ToList()
        };
    }

    private static WallpaperItemViewModel ToWallpaperItem(SavedWallpaperViewModel saved)
    {
        return new WallpaperItemViewModel(new WallpaperSummary
        {
            Id = saved.Model.Id,
            Url = saved.Model.Url,
            Resolution = saved.Model.Resolution,
            Category = saved.Model.Category,
            Purity = saved.Model.Purity,
            Favorites = saved.Model.Favorites,
            Views = saved.Model.Views,
            Source = saved.Model.Source,
            Path = saved.Model.DownloadUrl,
            Thumbs = new WallpaperThumbs
            {
                Large = saved.Model.ThumbnailUrl,
                Original = saved.Model.PreviewUrl,
                Small = saved.Model.ThumbnailUrl
            }
        });
    }

    private void ReplaceMonitors(IEnumerable<MonitorInfo> monitors)
    {
        Monitors.Clear();
        foreach (var monitor in monitors)
        {
            Monitors.Add(monitor);
        }
    }

    private async Task ApplyWallpaperByModeAsync(WallpaperItemViewModel wallpaper)
    {
        switch (SelectedMultiMonitorMode)
        {
            case "all_same":
            {
                var file = await _wallpaperService.DownloadAsync(wallpaper.DownloadUrl, wallpaper.Id);
                _wallpaperService.Apply(file, WallpaperService.AllDisplaysId);
                break;
            }
            case "all_different":
            {
                var monitors = Monitors.Where(x => !x.IsAllDisplays).ToList();
                if (monitors.Count == 0)
                {
                    var fallback = await _wallpaperService.DownloadAsync(wallpaper.DownloadUrl, wallpaper.Id);
                    _wallpaperService.Apply(fallback, WallpaperService.AllDisplaysId);
                    break;
                }

                var sourceItems = GetRotationSourceItems();
                if (sourceItems.Count == 0)
                {
                    sourceItems.Add(wallpaper);
                }

                var assignments = new Dictionary<string, string>();
                for (var i = 0; i < monitors.Count; i++)
                {
                    var item = sourceItems[(GetRotationStartIndex(sourceItems, wallpaper) + i) % sourceItems.Count];
                    var file = await _wallpaperService.DownloadAsync(item.DownloadUrl, item.Id);
                    assignments[monitors[i].Id] = file;
                    AddToHistory(item);
                }

                _wallpaperService.ApplyPerMonitor(assignments);
                break;
            }
            default:
            {
                var file = await _wallpaperService.DownloadAsync(wallpaper.DownloadUrl, wallpaper.Id);
                _wallpaperService.Apply(file, SelectedMonitor?.Id ?? WallpaperService.AllDisplaysId);
                break;
            }
        }
    }

    private int GetRotationStartIndex(IReadOnlyList<WallpaperItemViewModel> sourceItems, WallpaperItemViewModel wallpaper)
    {
        var index = sourceItems.ToList().FindIndex(x => x.Id == wallpaper.Id);
        return index < 0 ? 0 : index;
    }

    private string BuildApplyStatus()
    {
        return SelectedMultiMonitorMode switch
        {
            "all_same" => "壁纸已应用到全部显示器。",
            "all_different" => "已为每个显示器分配不同壁纸。",
            _ => $"壁纸已应用到 {SelectedMonitor?.Name ?? "全部显示器"}。"
        };
    }
}
