using OneColumnEncoder.Models;
using OneColumnEncoder.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OneColumnEncoder.Components;

public partial class RepartTrackEditor : UserControl
{
    public RepartTrackEditor()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => SyncToolSelection();
        Loaded += (_, _) => SyncToolSelection();
    }

    private RepartConfVM? Vm => DataContext as RepartConfVM;

    private void ToolButton_Click(object sender, RoutedEventArgs e)
    {
        if (Vm == null || sender is not FrameworkElement { Tag: string tag }) return;
        if (!Enum.TryParse(tag, out RepartDividerKind kind)) return;
        Vm.CurrentDividerKind = kind;
    }

    private void SyncToolSelection()
    {
        RepartConfVM? vm = Vm;
        if (vm == null) return;

        SplitToolButton.IsChecked = vm.CurrentDividerKind == RepartDividerKind.Split;
        RippleRightToolButton.IsChecked = vm.CurrentDividerKind == RepartDividerKind.RippleRightDelete;
        RippleLeftToolButton.IsChecked = vm.CurrentDividerKind == RepartDividerKind.RippleLeftDelete;
        ChapterToolButton.IsChecked = vm.CurrentDividerKind == RepartDividerKind.Chapter;
    }

    private void DividerInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Vm is not { } vm) return;

        vm.CommitDividerInput();
        if (sender is TextBox box)
            box.SelectAll();
        e.Handled = true;
    }

    private void AddDivider_Click(object sender, RoutedEventArgs e) =>
        Vm?.AddEpisodeCommand.Execute(null);
}
