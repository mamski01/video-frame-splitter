using SixLabors.ImageSharp.Formats.Jpeg;

namespace VideoFrameSplitter.Services;

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;

public class VideoSplitter : IVideoSplitter
{
    public string FullPath { get; }
    public string FileName { get; }
    public string FileNameWithoutExtension { get; }
    public string FileRootFolderPath { get; }

    private VideoSplitter(string fullPath)
    {
        FullPath = fullPath;
        FileName = Path.GetFileName(fullPath);
        FileNameWithoutExtension = Path.GetFileNameWithoutExtension(fullPath);
        FileRootFolderPath = Path.GetDirectoryName(fullPath)
                             ?? throw new InvalidOperationException("Unable to determine directory.");
    }

    /// <summary>
    /// Async factory to create & prepare the splitter.
    /// </summary>
    public static async Task<VideoSplitter> CreateAsync(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            throw new ArgumentException("Path cannot be empty.", nameof(fullPath));

        fullPath = Path.GetFullPath(fullPath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException("File not found.", fullPath);

        if (!fullPath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("File must have an .mp4 extension.", nameof(fullPath));

        var splitter = new VideoSplitter(fullPath);
        await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official)
            .ConfigureAwait(false);
        return splitter;
    }

    /// <summary>
    /// Splits the MP4 into sequential JPEGs (maxFrames limit) in a subfolder named after the file.
    /// </summary>
    /// <param name="maxFrames">Maximum number of frames to extract (default 1000).</param>
    public async Task SplitInFramesAsync(int maxFrames = 1000)
    {
        string baseName  = FileNameWithoutExtension;
        string outputDir = Path.Combine(FileRootFolderPath, baseName);
        Directory.CreateDirectory(outputDir);

        string pattern = Path.Combine(outputDir, $"{baseName}_%05d.jpg");
        string args    = $"-i \"{FullPath}\" -q:v 2 -frames:v {maxFrames} \"{pattern}\"";

        var conversion = FFmpeg.Conversions.New()
            .AddParameter(args, ParameterPosition.PreInput);

        await conversion.Start().ConfigureAwait(false);
    }

/// <summary>
    /// Splits the MP4 into per-frame difference masks against a provided image,
    /// black where frames and reference match within tolerance, otherwise show frame pixel.
    /// </summary>
    /// <param name="diffImagePath">Path to the reference image.</param>
    /// <param name="maxFrames">Maximum frames to process.</param>
    /// <param name="tolerance">Channel difference tolerance (0–255).</param>
    public async Task SplitInFramesDiffFromImageAsync(
        string diffImagePath,
        int maxFrames = 1000,
        byte tolerance = 12)
    {
        if (string.IsNullOrWhiteSpace(diffImagePath))
            throw new ArgumentException("Path cannot be empty.", nameof(diffImagePath));

        diffImagePath = Path.GetFullPath(diffImagePath);
        if (!File.Exists(diffImagePath))
            throw new FileNotFoundException("Diff image not found.", diffImagePath);

        string baseName  = $"{FileNameWithoutExtension}_diff";
        string outputDir = Path.Combine(FileRootFolderPath, baseName);
        Directory.CreateDirectory(outputDir);

        // 1. Extract frames to temp directory
        string tempDir = Path.Combine(FileRootFolderPath, $"{FileNameWithoutExtension}_temp");
        if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        Directory.CreateDirectory(tempDir);

        string framePattern = Path.Combine(tempDir, $"{FileNameWithoutExtension}_%05d.jpg");
        await FFmpeg.Conversions.New()
            .AddParameter(
                $"-i \"{FullPath}\" -q:v 2 -frames:v {maxFrames} \"{framePattern}\"",
                ParameterPosition.PreInput)
            .Start()
            .ConfigureAwait(false);

        // 2. Load reference image once
        using Image<Rgba32> reference = Image.Load<Rgba32>(diffImagePath);

        // 3. Process each extracted frame
        var frameFiles = Directory.EnumerateFiles(tempDir, "*.jpg")
                                  .OrderBy(f => f)
                                  .Take(maxFrames);
        int count = 1;
        foreach (var framePath in frameFiles)
        {
            using Image<Rgba32> frame = Image.Load<Rgba32>(framePath);
            int width  = Math.Min(frame.Width,  reference.Width);
            int height = Math.Min(frame.Height, reference.Height);

            using var mask = new Image<Rgba32>(width, height);
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width;  x++)
            {
                Rgba32 pxFrame = frame[x, y];
                Rgba32 pxRef   = reference[x, y];
                bool nearEqual =
                    Math.Abs(pxFrame.R - pxRef.R) <= tolerance &&
                    Math.Abs(pxFrame.G - pxRef.G) <= tolerance &&
                    Math.Abs(pxFrame.B - pxRef.B) <= tolerance;

                mask[x, y] = nearEqual
                    ? new Rgba32(0, 0, 0)
                    : pxFrame;
            }

            string outFile = Path.Combine(outputDir, $"{baseName}_{count:D5}.jpg");
            mask.SaveAsJpeg(outFile, new JpegEncoder());
            count++;
        }

        // 4. Cleanup temp frames
        Directory.Delete(tempDir, true);
    }
}
