using System.Globalization;

namespace OneColumnEncoder.Components;

/// <summary>
/// Six-digit RGB HEX input (no alpha channel). The "HEX #" prefix chip previews the color and
/// switches its text between black and white for contrast.
/// </summary>
public partial class HexColorTextBox : UserControl
{
    private const int MaxHexLength = 6;
    private const string DefaultHex = "000000";

    private bool _syncingText;

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(HexColorTextBox),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextChanged,
                CoerceText));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public HexColorTextBox()
    {
        InitializeComponent();
        DataObject.AddPastingHandler(InputBox, InputBox_Pasting);
        PrefixChip.SizeChanged += PrefixChip_SizeChanged;
        UpdatePreview(Text);
    }

    private static object CoerceText(DependencyObject d, object baseValue) =>
        NormalizeHex(baseValue as string);

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((HexColorTextBox)d).ApplyText(e.NewValue as string ?? string.Empty);
    }

    private void ApplyText(string text)
    {
        if (!_syncingText && InputBox.Text != text)
        {
            int caret = InputBox.CaretIndex;
            _syncingText = true;
            InputBox.Text = text;
            InputBox.CaretIndex = Math.Min(caret, text.Length);
            _syncingText = false;
        }
        UpdatePreview(text);
    }

    private void InputBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (_syncingText) return;

        string raw = InputBox.Text ?? string.Empty;
        string normalized = NormalizeHex(raw);
        if (!string.Equals(raw, normalized, StringComparison.Ordinal))
        {
            int caret = InputBox.CaretIndex;
            _syncingText = true;
            InputBox.Text = normalized;
            InputBox.CaretIndex = Math.Min(caret, normalized.Length);
            _syncingText = false;
        }

        SetCurrentValue(TextProperty, normalized);
        UpdatePreview(normalized);
    }

    private void InputBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
    {
        e.Handled = !IsValidInsertion(e.Text);
    }

    private void InputBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(Text))
            SetCurrentValue(TextProperty, DefaultHex);
    }

    private void InputBox_Pasting(object sender, DataObjectPastingEventArgs e)
    {
        string? pastedText = e.DataObject.GetData(DataFormats.UnicodeText) as string
            ?? e.DataObject.GetData(DataFormats.Text) as string;
        if (pastedText is null || !IsValidInsertion(pastedText))
            e.CancelCommand();
    }

    private bool IsValidInsertion(string insertedText)
    {
        if (string.IsNullOrEmpty(insertedText)) return false;
        foreach (char character in insertedText)
        {
            if (!IsHexDigit(character)) return false;
        }

        int proposedLength = (InputBox.Text?.Length ?? 0)
            - InputBox.SelectionLength
            + insertedText.Length;
        return proposedLength <= MaxHexLength;
    }

    private void PrefixChip_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        InputBox.Padding = new Thickness(PrefixChip.ActualWidth + 3, 0, 0, 0);
    }

    private void UpdatePreview(string hex)
    {
        string sixDigits = string.IsNullOrEmpty(hex) ? DefaultHex : hex.PadRight(MaxHexLength, '0');
        int rgb = int.Parse(sixDigits, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        byte red = (byte)((rgb >> 16) & 0xFF);
        byte green = (byte)((rgb >> 8) & 0xFF);
        byte blue = (byte)(rgb & 0xFF);

        SolidColorBrush background = new(Color.FromRgb(red, green, blue));
        background.Freeze();
        PrefixChip.Background = background;

        // Same perceived-brightness threshold as the ImgPreviewer color picker.
        bool isLight = 0.299 * red + 0.587 * green + 0.114 * blue > 128d;
        PrefixLabel.Foreground = isLight ? Brushes.Black : Brushes.White;
    }

    private static string NormalizeHex(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        Span<char> buffer = stackalloc char[MaxHexLength];
        int length = 0;
        foreach (char character in value)
        {
            if (length == MaxHexLength) break;
            if (!IsHexDigit(character)) continue;
            buffer[length++] = char.ToUpperInvariant(character);
        }
        return new string(buffer[..length]);
    }

    private static bool IsHexDigit(char character) =>
        character is >= '0' and <= '9'
        or >= 'A' and <= 'F'
        or >= 'a' and <= 'f';
}
