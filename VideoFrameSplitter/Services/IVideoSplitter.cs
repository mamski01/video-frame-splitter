namespace VideoFrameSplitter.Services;

public interface IVideoSplitter
{
    public Task SplitInFramesAsync();
    public Task SplitInFramesDiffFromImageAsync(string diffImagePath);
}