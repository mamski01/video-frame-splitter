

namespace VideoFrameSplitter.Services;

using System;
using System.IO;
using System.Threading.Tasks;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;

public class VideoSplitter : IVideoSplitter
{
    public string FullPath { get; }
    public string FileName { get; }
    public string FileNameWithoutExtension { get; }
    public string FileRootFolderPath { get; }

    private VideoSplitter(string fullPath)
    {
        // assign your properties but do _not_ call downloader here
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
        // run your validation exactly as in the ctor
        if (string.IsNullOrWhiteSpace(fullPath))
            throw new ArgumentException("Path cannot be empty.", nameof(fullPath));
        fullPath = Path.GetFullPath(fullPath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("File not found.", fullPath);
        if (!fullPath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("File must have an .mp4 extension.", nameof(fullPath));

        // now actually create
        var splitter = new VideoSplitter(fullPath);

        // and asynchronously download FFmpeg
        await FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official)
            .ConfigureAwait(false);

        return splitter;
    }
    
    /// <summary>
    /// Splits the MP4 into sequential JPEGs in a subfolder named after the file (without extension).
    /// </summary>
    public async Task SplitInFramesAsync()
    {
        string baseName    = this.FileNameWithoutExtension;
        string outputDir   = Path.Combine(FileRootFolderPath, baseName);
        Directory.CreateDirectory(outputDir);
        

        // build and start conversion
        string input       = FullPath;
        string pattern     = Path.Combine(outputDir, $"{baseName}_%05d.jpg");
        var conversion     = FFmpeg.Conversions.New()
            .AddParameter($"-i \"{input}\" -q:v 2 \"{pattern}\"", ParameterPosition.PreInput);

        await conversion.Start();
    }

   /// <summary>
/// Splits the MP4 into per-frame difference images against a provided image,
/// saving JPEGs in a subfolder named "{OriginalFileName}_diff".
/// </summary>
/// <param name="diffImagePath">Path to the reference image to diff against.</param>
/// <exception cref="ArgumentException">
/// Thrown if diffImagePath is null/empty or not a supported image extension.
/// </exception>
/// <exception cref="FileNotFoundException">
/// Thrown if the diff image file does not exist.
/// </exception>
public async Task SplitInFramesDiffFromImageAsync(string diffImagePath)
{
    // 1) Validate diffImagePath
    if (string.IsNullOrWhiteSpace(diffImagePath))
        throw new ArgumentException("Path cannot be empty.", nameof(diffImagePath));

    diffImagePath = Path.GetFullPath(diffImagePath);
    if (!File.Exists(diffImagePath))
        throw new FileNotFoundException("Diff image not found.", diffImagePath);

    // Only allow common raster formats
    var supported = new[] { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff" };
    var ext = Path.GetExtension(diffImagePath);
    if (!supported.Contains(ext, StringComparer.OrdinalIgnoreCase))
        throw new ArgumentException(
            $"Diff image must be one of: {string.Join(", ", supported)}", 
            nameof(diffImagePath));

    // 2) Prepare output directory
    string baseName  = $"{FileNameWithoutExtension}_diff";
    string outputDir = Path.Combine(FileRootFolderPath, baseName);
    Directory.CreateDirectory(outputDir);

    // 3) Build FFmpeg command:
    //    -i <video>       : input video
    //    -loop 1 -i <img> : loop the static image for the duration of the video
    //    -filter_complex "[0:v][1:v]blend=all_mode='difference'"
    //    -vsync 0         : output exactly one image per input frame
    //    -q:v 2           : high‐quality JPEG
    string inputVideo = FullPath;
    string pattern    = Path.Combine(outputDir, $"{baseName}_%05d.jpg");

    var conversion = FFmpeg.Conversions.New()
        .AddParameter($@"-i ""{inputVideo}"" -loop 1 -i ""{diffImagePath}"" -filter_complex ""[0:v][1:v]blend=all_mode='difference'"" -vsync 0 -q:v 2 ""{pattern}""",
                      ParameterPosition.PreInput);

    // 4) Run the conversion
    await conversion.Start().ConfigureAwait(false);
}
}