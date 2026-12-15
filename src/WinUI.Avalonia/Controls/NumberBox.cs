using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Input.TextInput;
using Avalonia.Media;
using Avalonia.Interactivity;

namespace WinUI.Avalonia.Controls;

public enum NumberBoxSpinButtonPlacementMode
{
    Hidden,
    Compact,
    Inline,
}

public enum NumberBoxValidationMode
{
    InvalidInputOverwritten,
    Disabled,
}

/// <summary>
/// Formats the display text of a NumberBox without changing its numeric value.
/// </summary>
public interface INumberRounder
{
    double RoundDouble(double value);
}

public enum RoundingAlgorithm
{
    RoundHalfAwayFromZero,
    RoundHalfToEven,
    RoundDown,
    RoundUp,
    RoundTowardZero,
}

public sealed class IncrementNumberRounder : INumberRounder
{
    public double Increment { get; set; } = 0.25;

    public RoundingAlgorithm RoundingAlgorithm { get; set; } = RoundingAlgorithm.RoundHalfAwayFromZero;

    public double RoundDouble(double value)
    {
        if (Increment <= 0 || double.IsNaN(value) || double.IsInfinity(value))
            return value;
        var scaled = value / Increment;
        var rounded = RoundingAlgorithm switch
        {
            RoundingAlgorithm.RoundHalfToEven => Math.Round(scaled, MidpointRounding.ToEven),
            RoundingAlgorithm.RoundDown => Math.Floor(scaled),
            RoundingAlgorithm.RoundUp => Math.Ceiling(scaled),
            RoundingAlgorithm.RoundTowardZero => Math.Truncate(scaled),
            _ => Math.Round(scaled, MidpointRounding.AwayFromZero),
        };
        return rounded * Increment;
    }
}

public interface INumberFormatter
{
    string Format(double value) => value.ToString(CultureInfo.CurrentCulture);

    string FormatDouble(double value) => Format(value);

    bool ParseDouble(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);

    string FormatInt(long value) => value.ToString(CultureInfo.CurrentCulture);

    bool ParseInt(string text, out long value) =>
        long.TryParse(text, NumberStyles.Integer, CultureInfo.CurrentCulture, out value);
}

/// <summary>
/// Culture aware decimal formatter with WinUI style fraction, integer and
/// grouping options. A fraction digit count of zero rounds to the nearest
/// integer.
/// </summary>
public sealed class DecimalFormatter : INumberFormatter
{
    public int FractionDigits { get; set; } = 2;

    public int IntegerDigits
    {
        get => MinimumIntegerDigits;
        set => MinimumIntegerDigits = Math.Max(1, value);
    }

    public int MinimumIntegerDigits { get; set; } = 1;

    public bool IsGrouped { get; set; } = true;

    public INumberRounder? NumberRounder { get; set; }

    public string Format(double value)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return string.Empty;

        var digits = Math.Clamp(FractionDigits, 0, 15);
        var rounded = NumberRounder?.RoundDouble(value) ?? Math.Round(value, digits, MidpointRounding.AwayFromZero);
        var info = (NumberFormatInfo)CultureInfo.CurrentCulture.NumberFormat.Clone();
        info.NumberDecimalDigits = digits;
        if (!IsGrouped)
            info.NumberGroupSeparator = string.Empty;
        var text = rounded.ToString("N" + digits, info);
        if (MinimumIntegerDigits <= 1)
            return text;

        var separatorIndex = text.IndexOf(info.NumberDecimalSeparator, StringComparison.Ordinal);
        var integerPart = separatorIndex >= 0 ? text[..separatorIndex] : text;

        var digitCount = integerPart.Count(char.IsDigit);
        if (digitCount >= MinimumIntegerDigits)
            return text;
        var firstDigit = 0;
        while (firstDigit < text.Length && !char.IsDigit(text[firstDigit]))
            firstDigit++;
        return text.Insert(firstDigit, new string('0', MinimumIntegerDigits - digitCount));
    }
}

public sealed class NumberBoxValueChangedEventArgs(double oldValue, double newValue) : RoutedEventArgs
{
    public double OldValue { get; } = oldValue;
    public double NewValue { get; } = newValue;
}

public class NumberBox : TemplatedControl
{
    public static readonly StyledProperty<double> ValueProperty =
        AvaloniaProperty.Register<NumberBox, double>(nameof(Value), double.NaN,
            defaultBindingMode: BindingMode.TwoWay, coerce: CoerceValue);
    public static readonly StyledProperty<double> MinimumProperty =
        AvaloniaProperty.Register<NumberBox, double>(nameof(Minimum), double.MinValue, coerce: (o, v) =>
            double.IsNaN(v) ? double.MinValue : v);
    public static readonly StyledProperty<double> MaximumProperty =
        AvaloniaProperty.Register<NumberBox, double>(nameof(Maximum), double.MaxValue, coerce: (o, v) =>
            double.IsNaN(v) ? double.MaxValue : v);
    public static readonly StyledProperty<double> SmallChangeProperty =
        AvaloniaProperty.Register<NumberBox, double>(nameof(SmallChange), 1);
    public static readonly StyledProperty<double> LargeChangeProperty =
        AvaloniaProperty.Register<NumberBox, double>(nameof(LargeChange), 10);
    public static readonly StyledProperty<NumberBoxSpinButtonPlacementMode> SpinButtonPlacementModeProperty =
        AvaloniaProperty.Register<NumberBox, NumberBoxSpinButtonPlacementMode>(nameof(SpinButtonPlacementMode), NumberBoxSpinButtonPlacementMode.Hidden);
    public static readonly StyledProperty<NumberBoxValidationMode> ValidationModeProperty =
        AvaloniaProperty.Register<NumberBox, NumberBoxValidationMode>(nameof(ValidationMode), NumberBoxValidationMode.InvalidInputOverwritten);
    public static readonly StyledProperty<string?> PlaceholderTextProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(PlaceholderText));
    public static readonly StyledProperty<bool> IsWrapEnabledProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(IsWrapEnabled));
    public static readonly StyledProperty<object?> HeaderProperty =
        AvaloniaProperty.Register<NumberBox, object?>(nameof(Header));
    public static readonly StyledProperty<IDataTemplate?> HeaderTemplateProperty =
        AvaloniaProperty.Register<NumberBox, IDataTemplate?>(nameof(HeaderTemplate));

    public static readonly StyledProperty<string?> DescriptionProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(Description));

    public static readonly StyledProperty<string?> TextProperty =
        AvaloniaProperty.Register<NumberBox, string?>(nameof(Text));

    public static readonly StyledProperty<bool> AcceptsExpressionProperty =
        AvaloniaProperty.Register<NumberBox, bool>(nameof(AcceptsExpression));

    public static readonly StyledProperty<INumberFormatter?> NumberFormatterProperty =
        AvaloniaProperty.Register<NumberBox, INumberFormatter?>(nameof(NumberFormatter));

    public static readonly StyledProperty<TextInputContentType> InputScopeProperty =
        TextBox.InputScopeProperty.AddOwner<NumberBox>(new StyledPropertyMetadata<TextInputContentType>(TextInputContentType.Number));
    public static readonly StyledProperty<TextReadingOrder> TextReadingOrderProperty =
        TextBox.TextReadingOrderProperty.AddOwner<NumberBox>();
    public static readonly StyledProperty<TextAlignment> TextAlignmentProperty =
        TextBox.TextAlignmentProperty.AddOwner<NumberBox>();
    public static readonly StyledProperty<bool> PreventKeyboardDisplayOnProgrammaticFocusProperty =
        TextBox.PreventKeyboardDisplayOnProgrammaticFocusProperty.AddOwner<NumberBox>();
    public static readonly StyledProperty<IBrush?> SelectionHighlightColorProperty =
        TextBox.SelectionHighlightColorProperty.AddOwner<NumberBox>();
    public static readonly StyledProperty<FlyoutBase?> SelectionFlyoutProperty =
        TextBox.SelectionFlyoutProperty.AddOwner<NumberBox>();

    public TextInputContentType InputScope
    {
        get => GetValue(InputScopeProperty);
        set => SetValue(InputScopeProperty, value);
    }

    public TextReadingOrder TextReadingOrder
    {
        get => GetValue(TextReadingOrderProperty);
        set => SetValue(TextReadingOrderProperty, value);
    }

    public TextAlignment TextAlignment
    {
        get => GetValue(TextAlignmentProperty);
        set => SetValue(TextAlignmentProperty, value);
    }

    public bool PreventKeyboardDisplayOnProgrammaticFocus
    {
        get => GetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty);
        set => SetValue(PreventKeyboardDisplayOnProgrammaticFocusProperty, value);
    }

    public IBrush? SelectionHighlightColor
    {
        get => GetValue(SelectionHighlightColorProperty);
        set => SetValue(SelectionHighlightColorProperty, value);
    }

    public FlyoutBase? SelectionFlyout
    {
        get => GetValue(SelectionFlyoutProperty);
        set => SetValue(SelectionFlyoutProperty, value);
    }

    private readonly TextCommandBarFlyout _commands = new();
    public NumberBox() => SetCurrentValue(SelectionFlyoutProperty, _commands);

    private TextBox? _textBox;
    private Button? _upButton;
    private Button? _downButton;
    private StackPanel? _spinButtons;
    private Popup? _popup;
    private Button? _popupUp;
    private Button? _popupDown;
    private bool _updating;
    private string? _formattedText;

    public double Value
    {
        get => GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double SmallChange
    {
        get => GetValue(SmallChangeProperty);
        set => SetValue(SmallChangeProperty, value);
    }

    public double LargeChange
    {
        get => GetValue(LargeChangeProperty);
        set => SetValue(LargeChangeProperty, value);
    }

    public NumberBoxSpinButtonPlacementMode SpinButtonPlacementMode
    {
        get => GetValue(SpinButtonPlacementModeProperty);
        set => SetValue(SpinButtonPlacementModeProperty, value);
    }

    public NumberBoxValidationMode ValidationMode
    {
        get => GetValue(ValidationModeProperty);
        set => SetValue(ValidationModeProperty, value);
    }

    public string? PlaceholderText
    {
        get => GetValue(PlaceholderTextProperty);
        set => SetValue(PlaceholderTextProperty, value);
    }

    public bool IsWrapEnabled
    {
        get => GetValue(IsWrapEnabledProperty);
        set => SetValue(IsWrapEnabledProperty, value);
    }

    public object? Header
    {
        get => GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public IDataTemplate? HeaderTemplate
    {
        get => GetValue(HeaderTemplateProperty);
        set => SetValue(HeaderTemplateProperty, value);
    }

    public string? Description
    {
        get => GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool AcceptsExpression
    {
        get => GetValue(AcceptsExpressionProperty);
        set => SetValue(AcceptsExpressionProperty, value);
    }

    public INumberFormatter? NumberFormatter
    {
        get => GetValue(NumberFormatterProperty);
        set => SetValue(NumberFormatterProperty, value);
    }

    public event EventHandler<NumberBoxValueChangedEventArgs>? ValueChanged;

    private static double CoerceValue(AvaloniaObject sender, double value)
    {
        var box = (NumberBox)sender;
        if (double.IsNaN(value) || box.ValidationMode == NumberBoxValidationMode.Disabled)
            return value;
        return Math.Clamp(value, box.Minimum, box.Maximum);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        DetachParts();
        base.OnApplyTemplate(e);
        _textBox = e.NameScope.Find<TextBox>("PART_TextBox");
        _upButton = e.NameScope.Find<Button>("PART_UpButton");
        _downButton = e.NameScope.Find<Button>("PART_DownButton");
        _spinButtons = e.NameScope.Find<StackPanel>("PART_SpinButtons");

        _popup = e.NameScope.Find<Popup>("PART_SpinPopup");
        _popupUp = e.NameScope.Find<Button>("PART_PopupUp");
        _popupDown = e.NameScope.Find<Button>("PART_PopupDown");
        if (_popupUp is not null) _popupUp.Click += OnUpClick;
        if (_popupDown is not null) _popupDown.Click += OnDownClick;
        if (_textBox is not null)
        {
            _textBox.DefaultSelectionFlyout = _commands;
            _textBox.AddHandler(KeyDownEvent, OnTextBoxKeyDown, RoutingStrategies.Tunnel);
            _textBox.LostFocus += OnTextBoxLostFocus;
            _textBox.GotFocus += OnTextBoxGotFocus;
        }
        if (_upButton is not null)
            _upButton.Click += OnUpClick;
        if (_downButton is not null)
            _downButton.Click += OnDownClick;

        // Evaluate initial text after all markup properties have been assigned. An explicit
        // numeric value takes priority, regardless of the order of attributes in XAML.
        if (_textBox != null && double.IsNaN(Value) && !string.IsNullOrEmpty(Text))
        {
            _textBox.Text = Text;
            CommitText(Text);
        }
        else UpdateTextFromValue();
        UpdateSpinButtonVisibility();
    }

    private void DetachParts()
    {
        if (_textBox is not null)
        {
            _textBox.DefaultSelectionFlyout = null;
            _textBox.RemoveHandler(KeyDownEvent, OnTextBoxKeyDown);
            _textBox.LostFocus -= OnTextBoxLostFocus;
            _textBox.GotFocus -= OnTextBoxGotFocus;
        }
        if (_popup is not null) _popup.IsOpen = false;
        if (_popupUp is not null) _popupUp.Click -= OnUpClick;
        if (_popupDown is not null) _popupDown.Click -= OnDownClick;
        if (_upButton is not null)
            _upButton.Click -= OnUpClick;
        if (_downButton is not null)
            _downButton.Click -= OnDownClick;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if ((change.Property == ValueProperty || change.Property == TextProperty) &&
            ControlAutomationPeer.FromElement(this) is NumberPeer peer)
            peer.Notify(change);
        if (change.Property == ValueProperty)
        {
            ValueChanged?.Invoke(this, new NumberBoxValueChangedEventArgs(change.GetOldValue<double>(), Value));
            UpdateTextFromValue();
            UpdateSpinButtonVisibility();
        }
        else if (change.Property == MinimumProperty || change.Property == MaximumProperty)
        {
            if (Minimum > Maximum)
            {
                if (change.Property == MinimumProperty)
                    SetCurrentValue(MaximumProperty, Minimum);
                else
                    SetCurrentValue(MinimumProperty, Maximum);
            }
            ClampExistingValue();
            UpdateSpinButtonVisibility();
        }
        else if (change.Property == ValidationModeProperty)
        {
            ClampExistingValue();
            UpdateSpinButtonVisibility();
        }
        else if (change.Property == SpinButtonPlacementModeProperty || change.Property == IsWrapEnabledProperty
                 || change.Property == SmallChangeProperty)
        {
            UpdateSpinButtonVisibility();
        }
        else if (change.Property == PlaceholderTextProperty && _textBox is not null)
        {
            _textBox.Watermark = PlaceholderText;
        }
        else if (change.Property == TextProperty && !_updating && _textBox != null)
        {
            _textBox.Text = Text;
            CommitText(Text);
        }
        else if (change.Property == NumberFormatterProperty)
        {
            UpdateTextFromValue();
        }
    }

    private void ClampExistingValue()
    {
        if (ValidationMode == NumberBoxValidationMode.Disabled || double.IsNaN(Value)) return;
        var clamped = Math.Clamp(Value, Minimum, Maximum);
        if (clamped != Value) SetCurrentValue(ValueProperty, clamped);
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        if (e.Handled || !IsKeyboardFocusWithin || e.Delta.Y == 0)
            return;
        Step(Math.Sign(e.Delta.Y) * SmallChange);
        e.Handled = true;
    }

    private void OnTextBoxGotFocus(object? sender, GotFocusEventArgs e)
    {
        _textBox?.SelectAll();
        UpdateSpinButtonVisibility();
    }
    private void OnTextBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        CommitText();
        UpdateSpinButtonVisibility();
    }

    private void UpdateSpinButtonVisibility()
    {
        if (_spinButtons is not null)
            _spinButtons.IsVisible = SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Inline;
        if (_popup is not null)
            _popup.IsOpen = SpinButtonPlacementMode == NumberBoxSpinButtonPlacementMode.Compact
                && _textBox?.IsFocused == true;

        var unlimited = IsWrapEnabled || ValidationMode == NumberBoxValidationMode.Disabled;
        var up = !double.IsNaN(Value) && (unlimited || Value < Maximum);
        var down = !double.IsNaN(Value) && (unlimited || Value > Minimum);
        if (_upButton is not null) _upButton.IsEnabled = up;
        if (_downButton is not null) _downButton.IsEnabled = down;
        if (_popupUp is not null) _popupUp.IsEnabled = up;
        if (_popupDown is not null) _popupDown.IsEnabled = down;
    }

    private void UpdateTextFromValue()
    {
        if (_textBox == null) return;
        // Limit only the display precision. The numeric property keeps its full precision.
        var text = string.Empty;
        if (!double.IsNaN(Value))
        {
            var display = Value.ToString("G10", CultureInfo.InvariantCulture);
            var rounded = double.Parse(display, CultureInfo.InvariantCulture);
            text = NumberFormatter?.FormatDouble(rounded) ?? rounded.ToString("G", CultureInfo.CurrentCulture);
        }
        _updating = true;
        try
        {
            if (_textBox is not null)
                _textBox.Text = text;
            _formattedText = text;
            SetCurrentValue(TextProperty, text);
        }
        finally { _updating = false; }
    }

    private void CommitText() => CommitText(_textBox?.Text);

    private void CommitText(string? input)
    {
        if (_updating) return;
        if (string.IsNullOrWhiteSpace(input))
        {
            SetCurrentValue(ValueProperty, double.NaN);
            UpdateTextFromValue();
            return;
        }

        // Never reparse rounded display text on a focus change.
        if (!double.IsNaN(Value) && input == _formattedText)
            return;
        var hasValue = AcceptsExpression
            ? NumberExpression.TryEvaluate(input, NumberFormatter, out var parsed)
            : ParseNumber(input, NumberFormatter, out parsed);
        if (!hasValue || double.IsInfinity(parsed))
        {
            if (ValidationMode == NumberBoxValidationMode.InvalidInputOverwritten)
                UpdateTextFromValue();
            else
            {
                _updating = true;
                try { SetCurrentValue(TextProperty, input); }
                finally { _updating = false; }
            }
            return;
        }

        SetCurrentValue(ValueProperty, parsed);
        UpdateTextFromValue();
    }

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                UpdateTextFromValue();
                e.Handled = true;
                break;
            case Key.Enter:
                CommitText();
                e.Handled = true;
                break;
            case Key.Up:
                Step(SmallChange);
                e.Handled = true;
                break;
            case Key.Down:
                Step(-SmallChange);
                e.Handled = true;
                break;
            case Key.PageUp:
                Step(LargeChange);
                e.Handled = true;
                break;
            case Key.PageDown:
                Step(-LargeChange);
                e.Handled = true;
                break;
        }
    }

    private void OnUpClick(object? sender, RoutedEventArgs e) => Step(SmallChange);
    private void OnDownClick(object? sender, RoutedEventArgs e) => Step(-SmallChange);

    private void Step(double delta)
    {
        CommitText();
        if (double.IsNaN(Value))
            return;
        var next = Value + delta;
        if (next > Maximum && (IsWrapEnabled || ValidationMode != NumberBoxValidationMode.Disabled))
            next = IsWrapEnabled ? Minimum : Maximum;
        else if (next < Minimum && (IsWrapEnabled || ValidationMode != NumberBoxValidationMode.Disabled))
            next = IsWrapEnabled ? Maximum : Minimum;
        SetCurrentValue(ValueProperty, next);
        UpdateTextFromValue();
    }


    protected override AutomationPeer OnCreateAutomationPeer() => new NumberPeer(this);

    private sealed class NumberPeer(NumberBox owner) : ControlAutomationPeer(owner), IRangeValueProvider, IValueProvider
    {
        public double Minimum => owner.Minimum;
        public double Maximum => owner.Maximum;
        public double SmallChange => owner.SmallChange;
        public double LargeChange => owner.LargeChange;
        public double Value => owner.Value;
        public bool IsReadOnly => !owner.IsEffectivelyEnabled;
        string IValueProvider.Value => owner.Text ?? string.Empty;
        protected override string GetClassNameCore() => nameof(NumberBox);
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Spinner;
        protected override string? GetNameCore() => base.GetNameCore() ?? owner.Header as string;

        public void SetValue(double value)
        {
            if (!IsReadOnly && double.IsFinite(value)) owner.SetCurrentValue(ValueProperty, value);
        }

        void IValueProvider.SetValue(string? value)
        {
            if (!IsReadOnly) owner.SetCurrentValue(TextProperty, value);
        }

        internal void Notify(AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == ValueProperty)
                RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, e.GetOldValue<double>(), e.GetNewValue<double>());
            if (e.Property == TextProperty)
                RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, e.GetOldValue<string?>(), e.GetNewValue<string?>());
        }
    }

    private static bool ParseNumber(string input, INumberFormatter? formatter, out double value)
    {
        bool ok = formatter != null ? formatter.ParseDouble(input, out value)
            : double.TryParse(input, NumberStyles.Number, CultureInfo.CurrentCulture, out value);
        return ok && double.IsFinite(value);
    }

    private static class NumberExpression
    {
        public static bool TryEvaluate(string? text, INumberFormatter? formatter, out double value)
        {
            value = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            var parser = new Parser(text, formatter);
            try
            {
                value = parser.ParseExpression();
                parser.SkipWhitespace();
                return parser.AtEnd && !double.IsInfinity(value);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private sealed class Parser
        {
            private readonly string _text;
            private int _index;
            private int _depth;

            private readonly INumberFormatter? _formatter;

            public Parser(string text, INumberFormatter? formatter)
            {
                _text = text;
                _formatter = formatter;
            }

            public bool AtEnd => _index >= _text.Length;

            public void SkipWhitespace()
            {
                while (_index < _text.Length && char.IsWhiteSpace(_text[_index]))
                    _index++;
            }

            public double ParseExpression()
            {
                var value = ParseTerm();
                while (true)
                {
                    SkipWhitespace();
                    if (Match('+')) value += ParseTerm();
                    else if (Match('-')) value -= ParseTerm();
                    else return value;
                }
            }

            private double ParseTerm()
            {
                var value = ParseFactor();
                while (true)
                {
                    SkipWhitespace();
                    if (Match('*')) value *= ParseFactor();
                    else if (Match('/'))
                    {
                        var divisor = ParseFactor();
                        value = divisor == 0 ? double.NaN : value / divisor;
                    }
                    else return value;
                }
            }

            private double ParseFactor()
            {
                if (++_depth > 128)
                    throw new FormatException();
                try { return ParseOperand(); }
                finally { _depth--; }
            }

            private double ParseOperand()
            {
                SkipWhitespace();
                // The WinUI expression grammar treats a leading minus as part of the
                // numeric token and applies operators of equal precedence left to right.
                var value = ParsePrimary();
                SkipWhitespace();
                while (Match('^'))
                {
                    SkipWhitespace();
                    value = Math.Pow(value, ParsePrimary());
                    SkipWhitespace();
                }
                return value;
            }

            private double ParsePrimary()
            {
                if (Match('('))
                {
                    var grouped = ParseExpression();
                    SkipWhitespace();
                    if (!Match(')')) throw new FormatException();
                    return grouped;
                }

                int start = _index;
                Match('-');
                int digits = _index;
                while (!AtEnd && !char.IsWhiteSpace(_text[_index]) &&
                    _text[_index] is not ('+' or '-' or '*' or '/' or '^' or '(' or ')'))
                    _index++;
                if (_index == digits || !ParseNumber(_text[start.._index], _formatter, out var number))
                    throw new FormatException();
                return number;
            }

            private bool Match(char value)
            {
                if (_index < _text.Length && _text[_index] == value)
                {
                    _index++;
                    return true;
                }
                return false;
            }
        }
    }
}
