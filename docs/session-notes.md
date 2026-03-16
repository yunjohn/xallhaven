# Session Notes

## Project

- Name: `Wallhaven Desktop`
- Stack: `C#`, `WPF`, `.NET 10`, Windows desktop app
- Target project: [Wallhaven.Desktop.csproj](D:\dev\c#\wallhaven\Wallhaven.Desktop.csproj)

## Current Status

The app is already beyond prototype stage and supports:

- Wallhaven search integration
- API Key based login/access flow
- Search filters:
  - category
  - purity
  - sorting
  - include tags
  - exclude tags
  - minimum resolution
  - color
- Pagination
- Wallpaper preview and download
- Set wallpaper
- Favorites
- History
- Auto-rotate
- Tray mode
- Start on boot
- Multi-monitor modes:
  - `single`
  - `all_same`
  - `all_different`
- Rotation sources:
  - `search`
  - `favorites`
  - `history`
- Tray quick actions:
  - next wallpaper
  - quick favorite
  - pause/resume rotation

## Important Files

- App startup: [App.xaml](D:\dev\c#\wallhaven\App.xaml), [App.xaml.cs](D:\dev\c#\wallhaven\App.xaml.cs)
- Main window: [MainWindow.xaml](D:\dev\c#\wallhaven\MainWindow.xaml), [MainWindow.xaml.cs](D:\dev\c#\wallhaven\MainWindow.xaml.cs)
- Main state/commands: [MainWindowViewModel.cs](D:\dev\c#\wallhaven\ViewModels\MainWindowViewModel.cs)
- Wallhaven API client: [WallhavenApiClient.cs](D:\dev\c#\wallhaven\Services\WallhavenApiClient.cs)
- Wallpaper system integration: [WallpaperService.cs](D:\dev\c#\wallhaven\Services\WallpaperService.cs)
- Settings persistence: [SettingsStore.cs](D:\dev\c#\wallhaven\Services\SettingsStore.cs)
- Auto-start: [AutoStartService.cs](D:\dev\c#\wallhaven\Services\AutoStartService.cs)
- Data models: [Models](D:\dev\c#\wallhaven\Models)

## Build / Run

Build:

```powershell
dotnet build Wallhaven.Desktop.csproj /p:UseSharedCompilation=false
```

Run normally:

```powershell
dotnet run --project Wallhaven.Desktop.csproj
```

Run in tray mode:

```powershell
dotnet run --project Wallhaven.Desktop.csproj -- --tray
```

## Current Practical Notes

- If `dotnet build` fails with `MSB3021` or `MSB3027`, it usually means a running `Wallhaven.Desktop.exe` is locking the build output.
- Fix by stopping the running app first, then build again.
- The app stores user settings under `%AppData%/WallhavenDesktop/settings.json`.
- API Key is DPAPI-protected in local settings.

## Recommended Next Steps

- Add smarter per-monitor strategies:
  - pin one monitor to favorites
  - let other monitors rotate from search/history
- Add tray actions for:
  - source switching
  - monitor mode switching with current state indication
- Add packaging/distribution:
  - publish profile
  - installer
  - app icon and branding cleanup

## Session Continuation Strategy

If Codex session restore is unavailable or incomplete on another machine, continue with:

1. Open this repository.
2. Read this file.
3. Open [README.md](D:\dev\c#\wallhaven\README.md).
4. Start Codex in repo root and say:

```text
Continue this Wallhaven Desktop session from docs/session-notes.md and inspect the current code before making changes.
```
