namespace OneColumnEncoder.Views;

/// <summary>
/// One preview window for every frame server flavour, the kind only selects the runner behind the view model.
/// </summary>
public partial class FrameServerPreviewerDialog : AdaptiveWindow
{
    public FrameServerPreviewerDialog(FrameServerPreviewerVM vm, ModalNavS modalNavS, Window? owner = null)
    {
        InitializeComponent();
        DataContext = vm;
        Owner = owner ?? Application.Current.MainWindow;

        Closed += (_, _) =>
        {
            vm.Dispose();
            modalNavS.Close();
        };

        Loaded += (_, _) => modalNavS.CurrentModalVM = vm;
    }

    /// <summary>Lets callers find the already open window of their own frame server kind.</summary>
    public FrameServerKind Kind => (DataContext as FrameServerPreviewerVM)?.Kind ?? FrameServerKind.VapourSynth;
}
