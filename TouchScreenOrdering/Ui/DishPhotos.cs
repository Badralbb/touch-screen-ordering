using System.Collections.Concurrent;
using System.Drawing.Imaging;
using ImageMagick;
using TouchScreenOrdering.Models;

namespace TouchScreenOrdering.Ui;

/// <summary>
/// Dish photos, taken from <c>Dishes.ImagePath</c> in the database: a web address (http/https) or a file path.
/// Photos are downloaded and decoded in the background and kept in memory; until one is ready (or if it
/// can't be loaded) the screens draw the illustration from <see cref="FoodArt"/> instead.
/// Decoded with Magick.NET, so JPEG, PNG, WebP, AVIF and most other formats work.
/// </summary>
internal static class DishPhotos
{
    /// <summary>Longest side kept in memory. The biggest photo area is the 1080 px wide item screen.</summary>
    private const uint MaxSide = 1600;

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    // Per image path: the decoded photo, or null when loading failed.
    private static readonly ConcurrentDictionary<string, Image?> Loaded = new();
    private static readonly ConcurrentDictionary<string, bool> Loading = new();

    /// <summary>Raised (on a background thread) when a photo has finished loading, so screens can repaint.</summary>
    public static event Action? Changed;

    /// <summary>The photo for this dish if it is ready, otherwise null. Never blocks.</summary>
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

    /// <summary>Starts loading every dish photo that isn't loaded yet, and retries the ones that failed.</summary>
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
                // No connection, missing file, not an image...: the illustration stays.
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

        // Otherwise a file: absolute, or relative to the kiosk's folder.
        return await File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, path));
    }

    private static Image Decode(byte[] bytes)
    {
        // Magick.NET reads the formats Windows GDI+ can't (WebP, AVIF) as well as JPEG/PNG.
        using var image = new MagickImage(bytes);
        image.AutoOrient(); // phone photos are often stored sideways with a rotation tag
        if (Math.Max(image.Width, image.Height) > MaxSide)
            image.Resize(MaxSide, MaxSide); // fits inside the box, keeping the proportions

        // Hand it to GDI+ as a PNG, then copy so the bitmap doesn't depend on the stream.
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
