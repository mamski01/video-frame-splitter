namespace VideoFrameSplitter.Services;

public interface IVideoSplitter
{
    public Task SplitInFramesAsync(int maxFrames);
    public Task SplitInFramesDiffFromImageAsync(string diffImagePath, int maxFrames, byte tolerance);
}