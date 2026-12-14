namespace OneColumnEncoder.Views;

public partial class FilterScribeModal : AdaptiveWindow
{
    public FilterScribeModal()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ApplyTextBoxContextMenus();
        ApplyFilterRowContextMenus();
        FreezeWindowHeight();
    }

    private void FreezeWindowHeight()
    {
        UpdateLayout();
        SizeToContent = SizeToContent.Manual;
        Height = ActualHeight;
    }

    private void UserInput_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (Keyboard.Modifiers != ModifierKeys.Control) return;

        var box = (TextBox)sender;
        double newSize = box.FontSize + (e.Delta > 0 ? 1 : -1);
        box.FontSize = double.Clamp(newSize, 8, 48);
        e.Handled = true;
    }

    // Zoom and pan state lives inside ImgPreviewer itself, only the resulting percentage is reported
    // back to the preview view model, so these buttons stay view-only handlers (Docs/ButtonManagement.md 6.4)
    private void ZoomFineOut_Click(object sender, RoutedEventArgs e) => PreviewViewer.ZoomFineOut();
    private void ZoomOut_Click(object sender, RoutedEventArgs e) => PreviewViewer.ZoomOut();
    private void ZoomIn_Click(object sender, RoutedEventArgs e) => PreviewViewer.ZoomIn();
    private void ZoomFineIn_Click(object sender, RoutedEventArgs e) => PreviewViewer.ZoomFineIn();
    private void ZoomFit_Click(object sender, RoutedEventArgs e) => PreviewViewer.Fit();
    private void Zoom100_Click(object sender, RoutedEventArgs e) => PreviewViewer.SetActualSize();
    private void Zoom200_Click(object sender, RoutedEventArgs e) => PreviewViewer.SetDoubleSize();

    private void ApplyTextBoxContextMenus()
    {
        foreach (TextBox textBox in EnumerateDescendants<TextBox>(this))
            textBox.ContextMenu = CreateTextBoxContextMenu();
    }

    private void ApplyFilterRowContextMenus()
    {
        if (TryFindResource("FilterRowButton") is not Style rowStyle)
            return;

        foreach (Button button in EnumerateDescendants<Button>(this))
        {
            if (!ReferenceEquals(button.Style, rowStyle))
                continue;

            MenuItem insert = new() { Header = FilterScribeVM.Lang.InsertText };
            insert.Click += (_, _) =>
            {
                if (button.Command?.CanExecute(button.CommandParameter) == true)
                    button.Command.Execute(button.CommandParameter);
            };

            button.ContextMenu = new ContextMenu { Items = { insert } };
        }
    }

    private static ContextMenu CreateTextBoxContextMenu()
    {
        ContextMenu menu = new();

        menu.Items.Add(CreateMenuItem("Lang.UndoText", ApplicationCommands.Undo));
        menu.Items.Add(CreateMenuItem("Lang.RedoText", ApplicationCommands.Redo));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Lang.CutText", ApplicationCommands.Cut));
        menu.Items.Add(CreateMenuItem("Lang.CopyText", ApplicationCommands.Copy));
        menu.Items.Add(CreateMenuItem("Lang.PasteText", ApplicationCommands.Paste));
        menu.Items.Add(CreateMenuItem("Lang.DeleteText", ApplicationCommands.Delete));
        menu.Items.Add(new Separator());
        menu.Items.Add(CreateMenuItem("Lang.SelectAllText", ApplicationCommands.SelectAll));

        return menu;
    }

    private static MenuItem CreateMenuItem(string headerProperty, RoutedUICommand command)
    {
        MenuItem item = new() { Command = command };

        BindingOperations.SetBinding(item, HeaderedItemsControl.HeaderProperty, new Binding($"PlacementTarget.DataContext.{headerProperty}")
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ContextMenu), 1)
        });

        BindingOperations.SetBinding(item, MenuItem.CommandTargetProperty, new Binding("PlacementTarget")
        {
            RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(ContextMenu), 1)
        });

        return item;
    }

    private static IEnumerable<T> EnumerateDescendants<T>(DependencyObject root) where T : DependencyObject
    {
        int count = VisualTreeHelper.GetChildrenCount(root);
        for (int i = 0; i < count; i++)
        {
            DependencyObject child = VisualTreeHelper.GetChild(root, i);
            if (child is T typed)
                yield return typed;

            foreach (T descendant in EnumerateDescendants<T>(child))
                yield return descendant;
        }
    }

    private void FFmpegFreeText_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter && e.Key != Key.Return)
            return;

        e.Handled = true;
    }

    private void FFmpegFreeText_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        string? text = e.SourceDataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.SourceDataObject.GetData(DataFormats.Text) as string;

        if (text is null) return;

        string normalized = text.Replace("\r", string.Empty).Replace("\n", string.Empty);
        if (normalized == text) return;

        DataObject dataObject = new();
        dataObject.SetData(DataFormats.UnicodeText, normalized);
        e.DataObject = dataObject;
    }
}
