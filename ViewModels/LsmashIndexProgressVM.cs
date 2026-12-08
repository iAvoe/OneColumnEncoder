using OneColumnEncoder.ScriptGeneration;

namespace OneColumnEncoder.ViewModels;

/// <summary>
/// Progress modal for pre-building .lwi indexes after source import.
/// </summary>
public class LsmashIndexProgressVM : BaseVM
{
    private readonly Action _closeAction;
    private CancellationTokenSource? _cancellationTokenSource;

    private string _currentFileTitle = string.Empty;
    private double _currentFileValue;
    private string _currentFileText = "0%";
    private double _overallValue;
    private string _overallText = "0%";
    private string _hintText = string.Empty;

    public static string WindowTitle => LsmashIndexLangProvider.WindowTitle;

    public string CurrentFileTitle
    {
        get => _currentFileTitle;
        set => SetProperty(ref _currentFileTitle, value);
    }

    public double CurrentFileValue
    {
        get => _currentFileValue;
        set => SetProperty(ref _currentFileValue, value);
    }

    public string CurrentFileText
    {
        get => _currentFileText;
        set => SetProperty(ref _currentFileText, value);
    }

    public double OverallValue
    {
        get => _overallValue;
        set => SetProperty(ref _overallValue, value);
    }

    public string OverallText
    {
        get => _overallText;
        set => SetProperty(ref _overallText, value);
    }

    public string HintText
    {
        get => _hintText;
        set => SetProperty(ref _hintText, value);
    }

    public CloseModalCmd CloseCmd { get; }

    public LsmashIndexProgressVM(Action closeAction)
    {
        _closeAction = closeAction;
        CloseCmd = new CloseModalCmd(closeAction);
    }

    public async Task RunIndexingAsync(IReadOnlyList<string> videoPaths)
    {
        _cancellationTokenSource = new CancellationTokenSource();
        LsmashIndexLangProvider lang = LsmashIndexLangProvider.Current;

        try
        {
            Progress<LsmashIndexProgress> progress = new(p =>
            {
                CurrentFileTitle = $"{p.CurrentIndex}/{p.TotalVideos}";
                CurrentFileValue = p.FilePercent;
                CurrentFileText = $"{p.FilePercent}%";
                OverallValue = p.OverallPercent;
                OverallText = $"{Math.Floor(p.OverallPercent)}%";
                HintText = p.AlreadyIndexed
                    ? string.Format(lang["LsmashIndex.AlreadyIndexed"], p.CurrentFileName)
                    : string.IsNullOrWhiteSpace(p.CapturedLine)
                        ? string.Format(lang["LsmashIndex.CurrentFile"], p.CurrentFileName)
                        : p.CapturedLine;
            });

            HintText = lang["LsmashIndex.Preparing"];
            CurrentFileTitle = $"0/{videoPaths.Count}";
            CurrentFileValue = 0;
            CurrentFileText = "0%";
            OverallValue = 0;
            OverallText = "0%";
            await LsmashIndexRunner.RunAsync(videoPaths, progress, _cancellationTokenSource.Token);
        }
        catch (OperationCanceledException)
        {
            // User cancelled or window closed
        }
        finally
        {
            // Ensure window close happens on UI thread
            Application.Current?.Dispatcher.Invoke(_closeAction);
        }
    }

    public override void Dispose()
    {
        _cancellationTokenSource?.Cancel();
        _cancellationTokenSource?.Dispose();
        base.Dispose();
    }
}
