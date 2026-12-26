using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;

namespace OneColumnEncoder.Components.Filters;

public enum CurveAddResult
{
    Added,
    Full,
    DuplicateInput,
    OutOfRange,
    EndpointLocked,
}

public enum CurveEditResult
{
    Changed,
    Unchanged,
    EndpointLocked,
    OutOfRange,
    InputOutOfRange,
}

public enum CurveNoticeKind
{
    None,
    Full,
    DuplicateInput,
    OutOfRange,
    EndpointLocked,
    InputRange,
    InvalidNumber,
}

/// <summary>Semantic notice raised by curve editing so callers can localize the text.</summary>
public readonly record struct CurveNotice(
    CurveNoticeKind Kind,
    int Value = 0,
    int Min = 0,
    int Max = 0);

/// <summary>
/// One control point. Only <see cref="CurveModel"/> mutates it, keeping the ordering,
/// uniqueness and endpoint constraints intact.
/// </summary>
public sealed class CurvePoint : INotifyPropertyChanged
{
    private int _input;
    private int _output;
    private bool _locked;

    internal CurvePoint(int input, int output)
    {
        _input = input;
        _output = output;
    }

    public int Input
    {
        get => _input;
        internal set => Set(ref _input, value, nameof(Input));
    }

    public int Output
    {
        get => _output;
        internal set => Set(ref _output, value, nameof(Output));
    }

    /// <summary>False for the fixed black/white endpoints; disables the list input boxes.</summary>
    public bool CanEdit => !_locked;

    /// <summary>False for the fixed black/white endpoints; disables the list delete button.</summary>
    public bool CanDelete => !_locked;

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void SetLocked(bool locked)
    {
        if (_locked == locked) return;
        _locked = locked;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanEdit)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CanDelete)));
    }

    private void Set<T>(ref T field, T value, string propertyName)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

/// <summary>
/// One fixed slot of the curve point list. The list holds one row per interior
/// point (the fixed endpoints are graph-only); slots past the current points
/// carry no point and render the placeholder dash while staying disabled.
/// </summary>
public sealed class CurvePointRow : INotifyPropertyChanged
{
    public const string PlaceholderText = "—";

    private CurvePoint? _point;

    internal CurvePointRow(CurvePoint? point) => SetPoint(point);

    /// <summary>The wrapped control point; null for placeholder slots.</summary>
    public CurvePoint? Point => _point;

    public bool CanEdit => _point?.CanEdit ?? false;

    public bool CanDelete => _point?.CanDelete ?? false;

    public string InputText => FormatLevel(_point?.Input);

    public string OutputText => FormatLevel(_point?.Output);

    internal void SetPoint(CurvePoint? point)
    {
        if (ReferenceEquals(_point, point)) return;
        if (_point is not null) _point.PropertyChanged -= OnPointPropertyChanged;
        _point = point;
        if (_point is not null) _point.PropertyChanged += OnPointPropertyChanged;
        OnPropertyChanged(nameof(Point));
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanDelete));
        OnPropertyChanged(nameof(InputText));
        OnPropertyChanged(nameof(OutputText));
    }

    private void OnPointPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(CurvePoint.Input):
            case nameof(CurvePoint.Output):
                OnPropertyChanged(nameof(InputText));
                OnPropertyChanged(nameof(OutputText));
                break;
            case nameof(CurvePoint.CanEdit):
                OnPropertyChanged(nameof(CanEdit));
                break;
            case nameof(CurvePoint.CanDelete):
                OnPropertyChanged(nameof(CanDelete));
                break;
        }
    }

    private static string FormatLevel(int? level) =>
        level?.ToString(CultureInfo.InvariantCulture) ?? PlaceholderText;

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}

/// <summary>
/// Control points and their rules: sorted by input, unique inputs, capped count,
/// and fixed black (0/0) and white (255/255) endpoints that cannot be moved,
/// added over, or deleted.
/// </summary>
public sealed class CurveModel
{
    public const int DefaultMaxPoints = 8;
    private const int Max = FfmpegCurve.MaxLevel;
    private readonly ObservableCollection<CurvePoint> _points = [];

    public CurveModel(int maxPoints = DefaultMaxPoints)
    {
        if (maxPoints < 2)
            throw new ArgumentOutOfRangeException(nameof(maxPoints));
        MaxPoints = maxPoints;
        Points = new ReadOnlyObservableCollection<CurvePoint>(_points);
        Reset();
    }

    public ReadOnlyObservableCollection<CurvePoint> Points { get; }

    /// <summary>Point cap including both fixed endpoints.</summary>
    public int MaxPoints { get; }

    public bool IsFull => _points.Count >= MaxPoints;

    /// <summary>True when every point lies on the diagonal, so the curve is the identity.</summary>
    public bool IsIdentity => _points.All(point => point.Input == point.Output);

    public event EventHandler? Changed;

    public bool Contains(CurvePoint point) => _points.Contains(point);

    public (int Input, int Output)[] Snapshot() =>
        [.. _points.Select(point => (point.Input, point.Output))];

    /// <summary>Restores the identity diagonal with the fixed endpoints.</summary>
    public void Reset()
    {
        _points.Clear();
        _points.Add(new CurvePoint(0, 0));
        _points.Add(new CurvePoint(Max, Max));
        OnChanged();
    }

    public CurveAddResult TryAdd(int input, int output, out CurvePoint? point)
    {
        point = null;
        if (!InRange(input) || !InRange(output)) return CurveAddResult.OutOfRange;
        if (input == 0 || input == Max) return CurveAddResult.EndpointLocked;
        if (_points.Any(existing => existing.Input == input)) return CurveAddResult.DuplicateInput;
        if (IsFull) return CurveAddResult.Full;

        point = new CurvePoint(input, output);
        _points.Insert(_points.Count(existing => existing.Input < input), point);
        OnChanged();
        return CurveAddResult.Added;
    }

    /// <summary>Removes an interior point; endpoints cannot be removed.</summary>
    public bool Remove(CurvePoint point)
    {
        int index = _points.IndexOf(point);
        if (index <= 0 || index >= _points.Count - 1) return false;
        _points.RemoveAt(index);
        OnChanged();
        return true;
    }

    /// <summary>
    /// Sets only the input from a list field. The value must stay strictly between
    /// the neighboring inputs so the point order never changes.
    /// </summary>
    public CurveEditResult TrySetInput(CurvePoint point, int input, out int min, out int max)
    {
        min = max = 0;
        int index = _points.IndexOf(point);
        if (index < 0) return CurveEditResult.Unchanged;
        if (index == 0 || index == _points.Count - 1) return CurveEditResult.EndpointLocked;

        min = _points[index - 1].Input + 1;
        max = _points[index + 1].Input - 1;
        if (!InRange(input)) return CurveEditResult.OutOfRange;
        if (input < min || input > max) return CurveEditResult.InputOutOfRange;
        if (point.Input == input) return CurveEditResult.Unchanged;

        point.Input = input;
        OnChanged();
        return CurveEditResult.Changed;
    }

    /// <summary>Sets only the output from a list field; endpoints are locked.</summary>
    public CurveEditResult TrySetOutput(CurvePoint point, int output)
    {
        int index = _points.IndexOf(point);
        if (index < 0) return CurveEditResult.Unchanged;
        if (index == 0 || index == _points.Count - 1) return CurveEditResult.EndpointLocked;
        if (!InRange(output)) return CurveEditResult.OutOfRange;
        if (point.Output == output) return CurveEditResult.Unchanged;

        point.Output = output;
        OnChanged();
        return CurveEditResult.Changed;
    }

    /// <summary>Drag/keyboard move: input is clamped between neighbors and output to 0..255.</summary>
    public CurveEditResult TryMoveTo(CurvePoint point, int input, int output)
    {
        int index = _points.IndexOf(point);
        if (index < 0) return CurveEditResult.Unchanged;
        if (index == 0 || index == _points.Count - 1) return CurveEditResult.EndpointLocked;

        int min = _points[index - 1].Input + 1;
        int max = _points[index + 1].Input - 1;
        input = Math.Clamp(input, min, max);
        output = Math.Clamp(output, 0, Max);
        if (point.Input == input && point.Output == output) return CurveEditResult.Unchanged;

        point.Input = input;
        point.Output = output;
        OnChanged();
        return CurveEditResult.Changed;
    }

    private static bool InRange(int value) => value is >= 0 and <= Max;

    private void OnChanged()
    {
        for (int i = 0; i < _points.Count; i++)
            _points[i].SetLocked(i == 0 || i == _points.Count - 1);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
