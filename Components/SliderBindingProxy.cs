namespace OneColumnEncoder.Components;

/// <summary>
/// Freezable bridge that hands the owning <see cref="IntegerSlider"/> to item-container bindings.
/// Item containers are styled while they are still being generated, before they are attached to
/// the items host, so <c>RelativeSource FindAncestor</c> lookups fail there and flood the output
/// with "Cannot find source" binding warnings. Binding through this proxy keeps the tick label
/// layout declarative without relying on the container's place in the visual tree.
/// </summary>
public sealed class SliderBindingProxy : Freezable
{
    public static readonly DependencyProperty SliderProperty = DependencyProperty.Register(
        nameof(Slider), typeof(IntegerSlider), typeof(SliderBindingProxy), new PropertyMetadata(null));

    public IntegerSlider? Slider
    {
        get => (IntegerSlider?)GetValue(SliderProperty);
        set => SetValue(SliderProperty, value);
    }

    protected override Freezable CreateInstanceCore() => new SliderBindingProxy();
}
