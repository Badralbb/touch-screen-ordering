using System.Collections.Concurrent;
using System.Drawing.Imaging;
using ImageMagick;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Ui;

internal static class DishPhotos
{
    private const uint MaxSide = 1600;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    private static readonly ConcurrentDictionary<string, Image?> Loaded = new();
    private static readonly ConcurrentDictionary<string, bool> Loading = new();

    public static event Action? Changed;

    public static Image? For(string dishId)
    {
        var path = Catalog.FindDish(dishId)?.ImagePath;
        if (string.IsNullOrWhiteSpace(path))
            return null;
        if (Loaded.TryGetValue(path, out var photo))
            return photo;
        Start(path);
        return null;
    }

    public static void Preload(IEnumerable<Dish> dishes)
    {
        foreach (var dish in dishes)
        {
            var path = dish.ImagePath;
            if (string.IsNullOrWhiteSpace(path) || (Loaded.TryGetValue(path, out var photo) && photo != null))
                continue;
            Start(path);
        }
    }

    private static void Start(string path)
    {
        if (!Loading.TryAdd(path, true))
            return;

        Task.Run(async () =>
        {
            Image? photo = null;
            try
            {
                photo = Decode(await ReadBytes(path));
            }
            catch (Exception)
            {
            }

            Loaded[path] = photo;
            Loading.TryRemove(path, out _);
            if (photo != null)
                Changed?.Invoke();
        });
    }

    private static async Task<byte[]> ReadBytes(string path)
    {
        if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return await Http.GetByteArrayAsync(uri);

        return await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, path));
    }

    private static Image Decode(byte[] bytes)
    {
        using var image = new MagickImage(bytes);
        image.AutoOrient();
        if (Math.Max(image.Width, image.Height) > MaxSide)
            image.Resize(MaxSide, MaxSide);

        using var png = new MemoryStream();
        image.Write(png, MagickFormat.Png);
        png.Position = 0;
        using var decoded = Image.FromStream(png);
        var photo = new Bitmap(decoded.Width, decoded.Height, PixelFormat.Format32bppPArgb);
        using var g = Graphics.FromImage(photo);
        g.DrawImage(decoded, new Rectangle(0, 0, photo.Width, photo.Height));
        return photo;
    }
}
