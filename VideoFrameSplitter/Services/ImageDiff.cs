using System;
using System.IO;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.PixelFormats;

public static class ImageDiff
{
    /// <summary>
    /// Creates a “mask” image: pixels are black if A and B are within
    /// the given tolerance, otherwise show the pixel from A.
    /// Saves it next to A as "{A}_diff_{B}.jpg".
    /// </summary>
    /// <param name="firstImagePath">JPEG path of image A.</param>
    /// <param name="secondImagePath">JPEG path of image B.</param>
    /// <param name="tolerance">
    /// Maximum absolute difference per channel to consider pixels “equal.”
    /// Typical values: 5–15.
    /// </param>
    /// <returns>Path of the saved diff image.</returns>
    public static string CreateDiffImage(
        string firstImagePath,
        string secondImagePath,
        byte tolerance = 12)
    {
        if (!File.Exists(firstImagePath))
            throw new FileNotFoundException("First image not found", firstImagePath);
        if (!File.Exists(secondImagePath))
            throw new FileNotFoundException("Second image not found", secondImagePath);

        // Load both images as 32-bit RGBA
        using Image<Rgba32> imgA = Image.Load<Rgba32>(firstImagePath);
        using Image<Rgba32> imgB = Image.Load<Rgba32>(secondImagePath);

        // Match to the smaller dimensions
        int width  = Math.Min(imgA.Width,  imgB.Width);
        int height = Math.Min(imgA.Height, imgB.Height);

        using var result = new Image<Rgba32>(width, height);

        for (int y = 0; y < height; y++)
        for (int x = 0; x < width;  x++)
        {
            Rgba32 a = imgA[x, y];
            Rgba32 b = imgB[x, y];

            // Compare per-channel within tolerance
            bool nearEqual =
               Math.Abs(a.R - b.R) <= tolerance &&
               Math.Abs(a.G - b.G) <= tolerance &&
               Math.Abs(a.B - b.B) <= tolerance;

            // Black if “equal”, otherwise keep A’s pixel
            result[x, y] = nearEqual
                          ? new Rgba32(0, 0, 0)
                          : a;
        }

        // Build output path
        string parentDir = Path.GetDirectoryName(firstImagePath)
                           ?? throw new InvalidOperationException("Cannot determine parent directory.");
        string baseA = Path.GetFileNameWithoutExtension(firstImagePath);
        string baseB = Path.GetFileNameWithoutExtension(secondImagePath);
        string outPath = Path.Combine(parentDir, $"{baseA}_diff_{baseB}.jpg");

        // Save as JPEG with default quality settings
        result.SaveAsJpeg(outPath, new JpegEncoder());

        return outPath;
    }
}
