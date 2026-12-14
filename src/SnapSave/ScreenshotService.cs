using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace SnapSave;

/// <summary>Captures the whole virtual desktop and saves it to disk.</summary>
public static class ScreenshotService
{
    public static string Save(AppSettings settings)
    {
        var bounds = System.Windows.Forms.SystemInformation.VirtualScreen;
        if (bounds.Width <= 0 || bounds.Height <= 0)
            throw new InvalidOperationException("Unable to determine screen size.");

        using var bitmap = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        Directory.CreateDirectory(settings.SaveFolder);
        var baseName = $"SnapSave_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";

        switch (settings.Format.ToUpperInvariant())
        {
            case "JPG":
            {
                var path = Path.Combine(settings.SaveFolder, baseName + ".jpg");
                var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
                using var paramsAll = new EncoderParameters(1);
                paramsAll.Param[0] = new EncoderParameter(Encoder.Quality, 92L);
                bitmap.Save(path, codec, paramsAll);
                return path;
            }
            case "BMP":
            {
                var path = Path.Combine(settings.SaveFolder, baseName + ".bmp");
                bitmap.Save(path, ImageFormat.Bmp);
                return path;
            }
            default:
            {
                var path = Path.Combine(settings.SaveFolder, baseName + ".png");
                bitmap.Save(path, ImageFormat.Png);
                return path;
            }
        }
    }
}