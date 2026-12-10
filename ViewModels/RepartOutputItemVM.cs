namespace OneColumnEncoder.ViewModels;

public sealed class RepartOutputItemVM(RepartOutputSegmentM model)
{
    public RepartOutputSegmentM Model { get; } = model;
    public string Name => Model.BaseName;
}
