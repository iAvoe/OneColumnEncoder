using System.IO;

namespace OneColumnEncoder.ViewModels;

public sealed class RepartSrcItemVM(string filePath, long firstFrame, long lastFrame)
{
    public string FilePath { get; } = filePath;
    public long FirstFrame { get; } = firstFrame;
    public long LastFrame { get; } = lastFrame;
    public string Name => Path.GetFileName(FilePath);
    public long FrameCount => LastFrame >= FirstFrame ? LastFrame - FirstFrame + 1 : 0;

    // Play affordance on the source block. Reading the source is not an edit, so
    // this never touches the undo stack.
    public bool CanOpenMedia => MediaPlaybackM.CanOpenMedia(FilePath);
}
