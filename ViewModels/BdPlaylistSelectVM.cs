using System.Collections.Specialized;
using System.Runtime.InteropServices;

namespace OneColumnEncoder.ViewModels;

public sealed class BdPlaylistSelectVM : BaseVM
{
    private const int ClipboardCopyRetryCount = 5;
    private const int ClipboardCopyRetryDelayMs = 100;
    private const int ClipboardCannotOpenHResult = unchecked((int)0x800401D0);

    private readonly Action _cancelAction;
    private readonly Action _confirmAction;
    private readonly DiscSourceKind _sourceKind;
    private readonly ButtonGroupVM _playlistButtons;
    private readonly ButtonGroupVM _finalPlaylistButtons1;
    private readonly ButtonGroupVM _finalPlaylistButtons2;
    private readonly ObservableCollection<BdPlaylistClusterM> _clusters = [];
    private readonly ObservableCollection<BdPlaylistM> _playlists = [];
    private readonly ObservableCollection<BdPlaylistM> _finalPlaylists = [];
    private readonly NotifyCollectionChangedEventHandler _finalPlaylistsChangedHandler;
    private BdPlaylistClusterM? _selectedCluster;
    private BdPlaylistM? _selectedPlaylist;
    private BdPlaylistM? _selectedFinalPlaylist;

    public BdPlaylistSelectVM(
        BdPlaylistScanResult scan,
        Action cancelAction,
        Action confirmAction)
    {
        _cancelAction = cancelAction;
        _confirmAction = confirmAction;
        _sourceKind = scan.SourceKind;
        _playlistButtons = ButtonGroupVM.CreateTwoButton(
            CancelText,
            AddToFinalText,
            new ActionCmd(_ => _cancelAction()),
            new ActionCmd(_ => AddToFinal()));
        _playlistButtons.B2_1Icon = SvgIconProvider.GameXMark;
        _playlistButtons.B2_2Icon = SvgIconProvider.GamePlus;

        _finalPlaylistButtons1 = ButtonGroupVM.CreateThreeButton(
            RemoveFromFinalText,
            MoveUpText,
            MoveDownText,
            new ActionCmd(_ => RemoveFromFinal()),
            new ActionCmd(_ => Move(-1)),
            new ActionCmd(_ => Move(+1)));
        _finalPlaylistButtons1.B3_3Icon = SvgIconProvider.GameDelete;

        _finalPlaylistButtons2 = ButtonGroupVM.CreateTwoButton(
            ClearAllText,
            ConfirmText,
            new ActionCmd(_ => ClearAll()),
            new ActionCmd(_ => Confirm()));
        _finalPlaylistButtons2.B2_1Icon = SvgIconProvider.GameXMark;
        _finalPlaylistButtons2.B2_2Icon = SvgIconProvider.GameCorrectMark;

        OpenContainingDirectoryCommand = new ActionCmd(
            parameter => OpenContainingDirectory(parameter as BdPlaylistM),
            parameter => CanOpenContainingDirectory(parameter as BdPlaylistM));
        OpenVideoCommand = new ActionCmd(
            parameter => OpenVideo(parameter as BdPlaylistM),
            parameter => CanOpenVideo(parameter as BdPlaylistM));
        PlayClipCommand = new ActionCmd(
            parameter => PlayClip(parameter as BdClipOptionM),
            parameter => parameter is BdClipOptionM clip && clip.CanOpenMedia);
        CopyPathCommand = new ActionCmd(
            parameter => CopyPath(parameter as BdPlaylistM),
            parameter => CanCopyPath(parameter as BdPlaylistM));

        Clusters = new ReadOnlyObservableCollection<BdPlaylistClusterM>(_clusters);
        Playlists = new ReadOnlyObservableCollection<BdPlaylistM>(_playlists);
        FinalPlaylists = new ReadOnlyObservableCollection<BdPlaylistM>(_finalPlaylists);

        foreach (BdPlaylistClusterM cluster in scan.Clusters)
            _clusters.Add(cluster);

        _finalPlaylistsChangedHandler = (_, _) => RefreshFinalPlaylistState();
        _finalPlaylists.CollectionChanged += _finalPlaylistsChangedHandler;

        SummaryText = string.Format(PlaylistSummaryFormat, scan.Clusters.Count, scan.Clusters.Sum(cluster => cluster.PlaylistCount));

        if (Clusters.Count > 0)
            SelectedCluster = Clusters[0];

        RefreshFinalPlaylistState();
    }

    public string ClustersTitle => RepartLangProvider.Current["PlaylistClusters"];
    public string PlaylistsTitle => _sourceKind == DiscSourceKind.Dvd
        ? RepartLangProvider.Current["PlaylistDvdTitles"]
        : RepartLangProvider.Current["PlaylistPlaylists"];
    public string FinalPlaylistsTitle => _sourceKind == DiscSourceKind.Dvd
        ? RepartLangProvider.Current["PlaylistDvdFinalTitles"]
        : RepartLangProvider.Current["PlaylistFinalPlaylists"];
    public static string AddToFinalText => RepartLangProvider.Current["PlaylistAddToFinal"];
    public static string RemoveFromFinalText => RepartLangProvider.Current["Remove"];
    public static string ClearAllText => RepartLangProvider.Current["PlaylistClearAll"];
    public static string MoveUpText => LangProviderBase.MoveUpText;
    public static string MoveDownText => LangProviderBase.MoveDownText;
    public static string CancelText => RepartLangProvider.Current["Cancel"];
    public static string ConfirmText => RepartLangProvider.Current["PlaylistConfirm"];
    public static string OpenContainingDirectoryText => RepartLangProvider.Current["PlaylistOpenContainingDirectory"];
    public static string OpenVideoText => RepartLangProvider.Current["PlaylistOpenVideo"];
    public static string ChooseClipText => RepartLangProvider.Current["PlaylistChooseClip"];
    public static string CopyPathText => RepartLangProvider.Current["PlaylistCopyPath"];
    public string PlaylistSummaryFormat => _sourceKind == DiscSourceKind.Dvd
        ? "{0} cluster(s) / {1} title(s)"
        : "{0} cluster(s) / {1} playlist(s)";
    public string FinalPlaylistSummaryFormat => _sourceKind == DiscSourceKind.Dvd
        ? "{0} title(s) | {1}"
        : "{0} playlist(s) | {1}";
    public string SelectedClusterFormat => _sourceKind == DiscSourceKind.Dvd
        ? "{0} title(s) | {1} | {2} clip(s) | {3} chapters"
        : "{0} playlist(s) | {1} | {2} clips | {3} chapters";
    public string SelectedPlaylistFormat => "{0} | {1} clips | {2} chapters";
    public string SelectedFinalPlaylistFormat => "{0} | {1} clips | {2} chapters";

    public string WindowTitle => _sourceKind == DiscSourceKind.Dvd
        ? RepartLangProvider.DvdPlaylistSelectWindowTitle
        : RepartLangProvider.BdPlaylistSelectWindowTitle;
    public string SummaryText { get; }
    public string FinalPlaylistSummaryText => FinalPlaylists.Count == 0
        ? string.Empty
        : string.Format(
            FinalPlaylistSummaryFormat,
            FinalPlaylists.Count,
            FormatTimeSpan(FinalPlaylists.Aggregate(TimeSpan.Zero, (sum, playlist) => sum + playlist.Duration)));
    public ReadOnlyObservableCollection<BdPlaylistClusterM> Clusters { get; }
    public ReadOnlyObservableCollection<BdPlaylistM> Playlists { get; }
    public ReadOnlyObservableCollection<BdPlaylistM> FinalPlaylists { get; }
    public ButtonGroupVM PlaylistButtons => _playlistButtons;
    public ButtonGroupVM FinalPlaylistButtons1 => _finalPlaylistButtons1;
    public ButtonGroupVM FinalPlaylistButtons2 => _finalPlaylistButtons2;
    public ActionCmd OpenContainingDirectoryCommand { get; }
    public ActionCmd OpenVideoCommand { get; }
    public ActionCmd PlayClipCommand { get; }
    public ActionCmd CopyPathCommand { get; }

    public BdPlaylistClusterM? SelectedCluster
    {
        get => _selectedCluster;
        set
        {
            if (SetProperty(ref _selectedCluster, value))
            {
                PopulatePlaylists(value);

                SelectedPlaylist = value?.Playlists.Count == 1 ? value.Playlists[0] : null;
                OnPropertyChanged(nameof(SelectedClusterSummaryText));
            }
        }
    }

    public BdPlaylistM? SelectedPlaylist
    {
        get => _selectedPlaylist;
        set
        {
            if (SetProperty(ref _selectedPlaylist, value))
            {
                OnPropertyChanged(nameof(SelectedPlaylistSummaryText));
                RefreshFinalPlaylistState();
            }
        }
    }

    public BdPlaylistM? SelectedFinalPlaylist
    {
        get => _selectedFinalPlaylist;
        set
        {
            if (SetProperty(ref _selectedFinalPlaylist, value))
            {
                OnPropertyChanged(nameof(SelectedFinalPlaylistSummaryText));
                RefreshFinalPlaylistState();
            }
        }
    }

    public bool CanAddToFinal => SelectedPlaylist != null
        && !FinalPlaylists.Any(playlist => string.Equals(playlist.SelectionKey, SelectedPlaylist.SelectionKey, StringComparison.OrdinalIgnoreCase));
    public bool CanRemoveFromFinal => SelectedFinalPlaylist != null;
    public bool CanMoveUp => SelectedFinalPlaylist != null && FinalPlaylists.IndexOf(SelectedFinalPlaylist) > 0;
    public bool CanMoveDown => SelectedFinalPlaylist != null
        && FinalPlaylists.Count > 1
        && FinalPlaylists.IndexOf(SelectedFinalPlaylist) < FinalPlaylists.Count - 1;

    public IReadOnlyList<string> FinalPlaylistPaths => [.. FinalPlaylists.Select(playlist => playlist.FilePath)];
    public IReadOnlyList<DiscTitleSelection> FinalSelections => [.. FinalPlaylists.Select(playlist => playlist.ToSelection())];
    public string SelectedClusterSummaryText => SelectedCluster == null
        ? string.Empty
        : string.Format(SelectedClusterFormat, SelectedCluster.PlaylistCount, SelectedCluster.DurationText, SelectedCluster.ClipCount, SelectedCluster.ChapterCount);
    public string SelectedPlaylistSummaryText => SelectedPlaylist == null
        ? string.Empty
        : string.Format(SelectedPlaylistFormat, SelectedPlaylist.DurationText, SelectedPlaylist.ClipCount, SelectedPlaylist.ChapterCount);
    public string SelectedFinalPlaylistSummaryText => SelectedFinalPlaylist == null
        ? string.Empty
        : string.Format(SelectedFinalPlaylistFormat, SelectedFinalPlaylist.DurationText, SelectedFinalPlaylist.ClipCount, SelectedFinalPlaylist.ChapterCount);

    private void AddToFinal()
    {
        if (!CanAddToFinal)
            return;

        _finalPlaylists.Add(SelectedPlaylist!);
        SelectedFinalPlaylist = SelectedPlaylist;
    }

    private void RemoveFromFinal()
    {
        if (SelectedFinalPlaylist == null)
            return;

        int index = _finalPlaylists.IndexOf(SelectedFinalPlaylist);
        _finalPlaylists.Remove(SelectedFinalPlaylist);
        SelectedFinalPlaylist = index < _finalPlaylists.Count ? _finalPlaylists[index] : (_finalPlaylists.Count > 0 ? _finalPlaylists[^1] : null);
    }

    private void Move(int delta)
    {
        if (SelectedFinalPlaylist == null)
            return;

        int index = _finalPlaylists.IndexOf(SelectedFinalPlaylist);
        int target = index + delta;
        if (target < 0 || target >= _finalPlaylists.Count)
            return;

        _finalPlaylists.Move(index, target);
        RefreshFinalPlaylistState();
    }

    private void ClearAll()
    {
        _finalPlaylists.Clear();
        SelectedFinalPlaylist = null;
    }

    private void RefreshFinalPlaylistState()
    {
        OnPropertyChanged(nameof(FinalPlaylistSummaryText));
        OnPropertyChanged(nameof(FinalPlaylistPaths));
        OnPropertyChanged(nameof(FinalSelections));
        OnPropertyChanged(nameof(CanAddToFinal));
        OnPropertyChanged(nameof(CanRemoveFromFinal));
        OnPropertyChanged(nameof(CanMoveUp));
        OnPropertyChanged(nameof(CanMoveDown));
        _playlistButtons.B2_2IsEnabled = CanAddToFinal;

        _finalPlaylistButtons1.B3_1IsEnabled = CanMoveUp;
        _finalPlaylistButtons1.B3_2IsEnabled = CanMoveDown;
        _finalPlaylistButtons1.B3_3IsEnabled = CanRemoveFromFinal;

        _finalPlaylistButtons2.B2_1IsEnabled = FinalPlaylists.Count > 0;
        _finalPlaylistButtons2.B2_2IsEnabled = FinalPlaylists.Count > 0;
    }

    private void Confirm()
    {
        if (FinalPlaylists.Count == 0)
            return;

        _confirmAction();
    }

    private static bool CanOpenContainingDirectory(BdPlaylistM? playlist) =>
        playlist?.CanOpenContainingDirectory ?? false;

    private static bool CanOpenVideo(BdPlaylistM? playlist) =>
        playlist?.CanOpenVideo ?? false;

    private static bool CanCopyPath(BdPlaylistM? playlist) =>
        playlist?.CanCopyPath ?? false;

    // Opens the folder containing the playlist (.mpls) file in Explorer,
    // with that file selected.
    private static void OpenContainingDirectory(BdPlaylistM? playlist)
    {
        if (playlist is not { CanOpenContainingDirectory: true })
            return;

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe")
            {
                Arguments = $"/select,\"{playlist.FilePath}\"",
                UseShellExecute = true
            });
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // No error surface is available in this selector; ignore launch failures.
        }
    }

    // Opens the first media file referenced by the playlist (usually the
    // matching STREAM/*.m2ts) with its default player, e.g. to preview a
    // candidate before adding it to the final playlist. The launch itself is
    // shared with the other play affordances through MediaPlaybackM.
    private static void OpenVideo(BdPlaylistM? playlist) =>
        MediaPlaybackM.OpenMedia(playlist?.FirstVideoPath);

    // Opens one clip chosen from the play menu of a multi-clip playlist.
    private static void PlayClip(BdClipOptionM? clip) =>
        MediaPlaybackM.OpenMedia(clip?.FilePath);

    // Copies the playlist (.mpls) file path to the clipboard.
    private static void CopyPath(BdPlaylistM? playlist)
    {
        if (playlist is not { CanCopyPath: true })
            return;

        for (int attempt = 0; attempt < ClipboardCopyRetryCount; attempt++)
        {
            try
            {
                Clipboard.SetText(playlist.FilePath);
                return;
            }
            catch (COMException exception) when (exception.ErrorCode == ClipboardCannotOpenHResult)
            {
                // Another process may hold the clipboard briefly. Do not let that transient
                // Windows-specific failure escape the button command (mirrors EncodingMonitorVM).
                if (attempt + 1 < ClipboardCopyRetryCount)
                    Thread.Sleep(ClipboardCopyRetryDelayMs);
            }
        }
    }

    private void PopulatePlaylists(BdPlaylistClusterM? cluster)
    {
        _playlists.Clear();
        if (cluster == null)
            return;

        foreach (BdPlaylistM playlist in cluster.Playlists)
            _playlists.Add(playlist);
    }

    public override void Dispose()
    {
        _finalPlaylists.CollectionChanged -= _finalPlaylistsChangedHandler;
        base.Dispose();
    }

    private static string FormatTimeSpan(TimeSpan value) => value.ToString(@"hh\:mm\:ss\.fff");
}
