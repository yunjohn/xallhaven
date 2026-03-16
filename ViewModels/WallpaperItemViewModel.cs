using Wallhaven.Desktop.Models;

namespace Wallhaven.Desktop.ViewModels;

public sealed class WallpaperItemViewModel
{
    public WallpaperItemViewModel(WallpaperSummary model)
    {
        Model = model;
    }

    public WallpaperSummary Model { get; }

    public string Id => Model.Id;
    public string PageUrl => Model.Url;
    public string DownloadUrl => Model.Path;
    public string ThumbnailUrl => Model.Thumbs.Large;
    public string PreviewUrl => Model.Thumbs.Original;
    public string Resolution => Model.Resolution;
    public string MetaLine => $"{Model.Category} / {Model.Purity} / {Model.Favorites} fav";
    public string DetailLine => $"{Model.Resolution} · {Model.Views} views · {Model.Favorites} favorites";
    public string SourceDisplay => string.IsNullOrWhiteSpace(Model.Source) ? "来源：Wallhaven 未提供外部来源。" : $"来源：{Model.Source}";

    public SavedWallpaper ToSavedWallpaper()
    {
        return new SavedWallpaper
        {
            Id = Model.Id,
            Url = Model.Url,
            ThumbnailUrl = Model.Thumbs.Large,
            PreviewUrl = Model.Thumbs.Original,
            DownloadUrl = Model.Path,
            Resolution = Model.Resolution,
            Category = Model.Category,
            Purity = Model.Purity,
            Favorites = Model.Favorites,
            Views = Model.Views,
            Source = Model.Source
        };
    }
}
