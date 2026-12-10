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

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Dispatcher.BeginInvoke(InitializePreviewHeightFromLayout, DispatcherPriority.Loaded);

        if (DataContext is RepartConfVM vm)
            vm.PropertyChanged += OnViewModelPropertyChanged;
    }

    // Keep the highlighted history row visible while the toolbar buttons move the
    // cursor through the same stack.
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(RepartConfVM.CurrentEditHistoryEntry)) return;

        Dispatcher.BeginInvoke(ScrollCurrentHistoryEntryIntoView, DispatcherPriority.Background);
    }

    private void ScrollCurrentHistoryEntryIntoView()
    {
        if (DataContext is not RepartConfVM vm || vm.CurrentEditHistoryEntry == null) return;

        if (HistoryList.ItemContainerGenerator.ContainerFromItem(vm.CurrentEditHistoryEntry)
            is FrameworkElement container)
            container.BringIntoView();
    }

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
