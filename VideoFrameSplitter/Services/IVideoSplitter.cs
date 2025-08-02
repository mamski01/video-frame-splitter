namespace VideoFrameSplitter.Services;

public interface IVideoSplitter
{
    public Task SplitInFramesAsync();
}