namespace VideoFrameSplitter.Services;

public class VideoSplitter : IVideoSplitter
{
    public string FullPath { get; }
    public string FileName { get; }
    public string FileRootFolderPath { get; }

    public VideoSplitter(string fullPath)
    {
        if (string.IsNullOrWhiteSpace(fullPath))
            throw new ArgumentException("Path cannot be empty.", nameof(fullPath));

        fullPath = Path.GetFullPath(fullPath);

        if (!File.Exists(fullPath))
            throw new FileNotFoundException("File not found.", fullPath);
        if (!fullPath.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("File must have an .mp4 extension.", nameof(fullPath));

        FullPath = fullPath;
        FileName = Path.GetFileName(fullPath);
        FileRootFolderPath = Path.GetDirectoryName(fullPath)
                             ?? throw new InvalidOperationException("Unable to determine directory.");
    }
    
    public void SplitInFrames()
    {
        
    }    
}