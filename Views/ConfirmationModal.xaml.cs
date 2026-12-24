namespace OneColumnEncoder.Views;

/// <summary>
/// Interaction logic for WarnErrModal.xaml
/// </summary>
public partial class ConfirmationModal : AdaptiveWindow
{
    public ConfirmationModal()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    // Window's own XAML Width binding never attaches (stays at the fallback), so the width is
    // applied here from the VM; the message column MaxWidth is bound in XAML like every other element.
    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is ConfirmationVM vm)
            Width = vm.WindowWidth;
    }

    private void CopyMessage_CanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = DataContext is ConfirmationVM vm
            && !string.IsNullOrWhiteSpace(vm.P1Text);
    }

    private void CopyMessage_Executed(object sender, ExecutedRoutedEventArgs e)
    {
        if (DataContext is ConfirmationVM vm)
            Clipboard.SetText(vm.P1Text);
    }
}
