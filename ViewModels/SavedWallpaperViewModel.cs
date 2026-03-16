using Wallhaven.Desktop.Models;

namespace Wallhaven.Desktop.ViewModels;

public sealed class SavedWallpaperViewModel
{
    public SavedWallpaperViewModel(SavedWallpaper model)
    {
        Model = model;
    }

    public SavedWallpaper Model { get; }

    public string Id => Model.Id;
    public string ThumbnailUrl => Model.ThumbnailUrl;
    public string PreviewUrl => Model.PreviewUrl;
    public string Resolution => Model.Resolution;
    public string MetaLine => $"{Model.Category} / {Model.Purity} / {Model.Favorites} fav";
}
