using System.Windows.Controls.Primitives;

namespace OneColumnEncoder.Views;

public partial class BdPlaylistSelectModal
{
    public BdPlaylistSelectModal()
    {
        InitializeComponent();
    }

    // Play affordance of a playlist row: a playlist that resolves to one clip plays
    // it directly, one that resolves to several clips first asks which clip to play.
    private void PlayClipButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: BdPlaylistM playlist } button ||
            DataContext is not BdPlaylistSelectVM vm)
            return;

        if (!playlist.HasMultipleClips)
        {
            vm.OpenVideoCommand.Execute(playlist);
            return;
        }

        ContextMenu menu = new()
        {
            PlacementTarget = button,
            Placement = PlacementMode.Bottom,
        };
        foreach (BdClipOptionM clip in playlist.ClipPlayOptions)
        {
            menu.Items.Add(new MenuItem
            {
                Header = clip.HeaderText,
                ToolTip = clip.FilePath,
                Command = vm.PlayClipCommand,
                CommandParameter = clip,
            });
        }

        menu.IsOpen = true;
    }
}
