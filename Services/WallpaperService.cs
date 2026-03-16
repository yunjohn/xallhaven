using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using Wallhaven.Desktop.Models;

namespace Wallhaven.Desktop.Services;

public sealed class WallpaperService
{
    private const int SetDesktopWallpaper = 20;
    private const int UpdateIniFile = 0x01;
    private const int SendWinIniChange = 0x02;
    public const string AllDisplaysId = "all";

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool SystemParametersInfo(
        int uiAction,
        int uiParam,
        string pvParam,
        int fWinIni);

    public async Task<string> DownloadAsync(string sourceUrl, string wallpaperId, CancellationToken cancellationToken = default)
    {
        var extension = Path.GetExtension(new Uri(sourceUrl).AbsolutePath);
        var fileName = string.IsNullOrWhiteSpace(extension) ? wallpaperId : wallpaperId + extension;
        var folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            "WallhavenDesktop");

        Directory.CreateDirectory(folder);

        var destination = Path.Combine(folder, fileName);
        using var client = new HttpClient();
        await using var source = await client.GetStreamAsync(sourceUrl, cancellationToken);
        await using var file = File.Create(destination);
        await source.CopyToAsync(file, cancellationToken);
        return destination;
    }

    public IReadOnlyList<MonitorInfo> GetMonitors()
    {
        var result = new List<MonitorInfo>
        {
            new() { Id = AllDisplaysId, Name = "全部显示器", IsAllDisplays = true }
        };

        try
        {
            using var desktopWallpaper = CreateDesktopWallpaper();
            var count = desktopWallpaper.GetMonitorDevicePathCount();
            for (uint i = 0; i < count; i++)
            {
                var id = desktopWallpaper.GetMonitorDevicePathAt(i);
                result.Add(new MonitorInfo
                {
                    Id = id,
                    Name = $"显示器 {i + 1}",
                    IsAllDisplays = false
                });
            }
        }
        catch
        {
            // Fall back to global wallpaper mode when per-monitor APIs are unavailable.
        }

        return result;
    }

    public void Apply(string filePath, string targetMonitorId)
    {
        if (string.IsNullOrWhiteSpace(targetMonitorId) || targetMonitorId == AllDisplaysId)
        {
            ApplyGlobal(filePath);
            return;
        }

        try
        {
            using var desktopWallpaper = CreateDesktopWallpaper();
            desktopWallpaper.SetWallpaper(targetMonitorId, filePath);
        }
        catch (COMException)
        {
            ApplyGlobal(filePath);
        }
    }

    public void ApplyPerMonitor(IReadOnlyDictionary<string, string> monitorWallpapers)
    {
        if (monitorWallpapers.Count == 0)
        {
            return;
        }

        try
        {
            using var desktopWallpaper = CreateDesktopWallpaper();
            foreach (var pair in monitorWallpapers)
            {
                desktopWallpaper.SetWallpaper(pair.Key, pair.Value);
            }
        }
        catch (COMException)
        {
            ApplyGlobal(monitorWallpapers.Values.First());
        }
    }

    private void ApplyGlobal(string filePath)
    {
        if (!SystemParametersInfo(SetDesktopWallpaper, 0, filePath, UpdateIniFile | SendWinIniChange))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    private static DesktopWallpaperComObject CreateDesktopWallpaper()
    {
        var type = Type.GetTypeFromCLSID(new Guid("C2CF3110-460E-4FC1-B9D0-8A1C0C9CC4BD"), throwOnError: true)!;
        var instance = (IDesktopWallpaper)Activator.CreateInstance(type)!;
        return new DesktopWallpaperComObject(instance);
    }

    private sealed class DesktopWallpaperComObject : IDisposable
    {
        public DesktopWallpaperComObject(IDesktopWallpaper inner)
        {
            Inner = inner;
        }

        public IDesktopWallpaper Inner { get; }

        public uint GetMonitorDevicePathCount() => Inner.GetMonitorDevicePathCount();

        public string GetMonitorDevicePathAt(uint monitorIndex) => Inner.GetMonitorDevicePathAt(monitorIndex);

        public void SetWallpaper(string monitorId, string wallpaper) => Inner.SetWallpaper(monitorId, wallpaper);

        public void Dispose()
        {
            Marshal.ReleaseComObject(Inner);
        }
    }

    [ComImport]
    [Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID);
        uint GetMonitorDevicePathCount();
        [return: MarshalAs(UnmanagedType.LPWStr)]
        string GetMonitorDevicePathAt(uint monitorIndex);
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out IntPtr displayRect);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
        void SetSlideshow(IntPtr items);
        IntPtr GetSlideshow();
        void SetSlideshowOptions(int options, uint slideshowTick);
        void GetSlideshowOptions(out int options, out uint slideshowTick);
        void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string monitorID, int direction);
        int GetStatus();
        bool Enable(bool enable);
    }
}
