using OneColumnEncoder.Converters;
using System.Windows.Threading;

namespace OneColumnEncoder.Views;

public partial class RepartConfModal : AdaptiveWindow
{
    public RepartConfModal()
    {
        InitializeComponent();
        Closing += OnClosing;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e) =>
        Dispatcher.BeginInvoke(InitializePreviewHeightFromLayout, DispatcherPriority.Loaded);

    private void InitializePreviewHeightFromLayout()
    {
        if (DataContext is not RepartConfVM vm || DividerPreviewHost.ActualWidth <= 0d)
            return;

        vm.PreviewHeight = PreviewAspectRatioHeightConverter.CalculateHeight(
            DividerPreviewHost.ActualWidth,
            vm.PreviewHeightMaximum);
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (DataContext is RepartConfVM vm)
            vm.InterruptWindowWork();
    }
}
