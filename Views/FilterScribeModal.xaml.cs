using OneColumnEncoder.Components.Filters;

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
        ApplyMouseReleaseTracking();
        FreezeWindowHeight();
    }

    // The Tweak dither checkbox rule is suppressed while a mouse button is held and
    // re-evaluated on release, so dragging a slider across its default does not clear
    // the checkbox on a transient all-default state.
    private void ApplyMouseReleaseTracking()
    {
        PreviewMouseDown += (_, _) =>
        {
            if (DataContext is FilterScribeVM vm) vm.TweakMouseButtonDown = true;
        };
        PreviewMouseUp += (_, _) =>
        {
            if (DataContext is FilterScribeVM vm)
            {
                vm.TweakMouseButtonDown = false;
                vm.EvaluateTweakDitherClear();
            }
        };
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

    private void CurvesGraph_Notice(object? sender, CurveNoticeEventArgs e)
    {
        if (DataContext is FilterScribeVM vm)
            vm.ReportCurveNotice(e.Notice);
    }

    private void CurvesGraph_SelectedPointChanged(object? sender, EventArgs e)
    {
        if (DataContext is FilterScribeVM vm && sender is CurveGraph graph)
            vm.CurvesSelectedPoint = graph.SelectedPoint;
    }

    private void CurvesAdd_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is FilterScribeVM vm)
            vm.AddCurvePoint();
    }

    private void CurvesAddBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key is not (Key.Enter or Key.Return)) return;
        e.Handled = true;
        if (DataContext is FilterScribeVM vm)
            vm.AddCurvePoint();
    }

    private void CurvesReset_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is FilterScribeVM vm)
            vm.ResetCurve();
    }

    private void CurvesPointDelete_Click(object sender, RoutedEventArgs e)
    {
        if (DataContext is FilterScribeVM vm
            && (sender as FrameworkElement)?.DataContext is CurvePointRow row)
        {
            vm.DeleteCurvePoint(row.Point);
        }
    }

    private void CurvesPointBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is not TextBox box
            || box.DataContext is not CurvePointRow row
            || row.Point is not CurvePoint point
            || DataContext is not FilterScribeVM vm)
        {
            return;
        }

        bool isInput = string.Equals(box.Tag as string, "Input", StringComparison.Ordinal);
        int current = isInput ? point.Input : point.Output;
        if (box.Text == current.ToString(CultureInfo.InvariantCulture)) return;

        if (isInput) vm.SetCurvePointInput(point, box.Text);
        else vm.SetCurvePointOutput(point, box.Text);
    }

    private void CurvesPointBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is not TextBox box
            || box.DataContext is not CurvePointRow row
            || row.Point is not CurvePoint point) return;

        bool isInput = string.Equals(box.Tag as string, "Input", StringComparison.Ordinal);
        int current = isInput ? point.Input : point.Output;
        string canonical = current.ToString(CultureInfo.InvariantCulture);
        if (box.Text != canonical)
            box.Text = canonical;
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
