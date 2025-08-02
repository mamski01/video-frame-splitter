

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
}