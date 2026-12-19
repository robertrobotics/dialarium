using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Automation;

internal sealed class GaugeAutomationPeer : ControlAutomationPeer, IValueProvider
{
    private readonly GaugeBase _gauge;
    private readonly RangeProvider _range;
    private string _lastValue;
    private string _lastName;
    private string _lastStatus;
    private string _lastHelp;
    private double? _lastEffective;
    private double _lastMinimum;
    private double _lastMaximum;

    public GaugeAutomationPeer(GaugeBase gauge) : base(gauge)
    {
        _gauge = gauge;
        _range = new RangeProvider(gauge);
        _lastValue = gauge.AccessibleValue;
        _lastName = GetName();
        _lastStatus = gauge.StatusText;
        _lastHelp = GetHelpText();
        _lastEffective = gauge.EffectiveValue;
        _lastMinimum = gauge.Minimum;
        _lastMaximum = gauge.Maximum;
    }

    public bool IsReadOnly => true;
    public string Value => _gauge.AccessibleValue;
    public void SetValue(string? value) => throw new InvalidOperationException("A telemetry gauge is read-only.");
    // A bounded instrument reads as a progress bar with a range; a bare numeric readout has no range and reads as text.
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        _gauge.IsBounded ? AutomationControlType.ProgressBar : AutomationControlType.Text;
    protected override string? GetNameCore()
    {
        var name = base.GetNameCore();
        return string.IsNullOrWhiteSpace(name) ? _gauge.Label : name;
    }
    protected override string? GetHelpTextCore() =>
        $"{base.GetHelpTextCore()} {_gauge.AccessibleValue}; {_gauge.RangeDescription} {(_gauge as InstrumentGaugeBase)?.ReadoutContent as string}".Trim();
    protected override string? GetItemStatusCore() => _gauge.StatusText;
    protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => [];

    protected override object? GetProviderCore(Type providerType) =>
        providerType == typeof(IRangeValueProvider)
            ? _gauge.HasUsableReading && _gauge.IsBounded ? _range : null
            : base.GetProviderCore(providerType);

    public void NotifyReadingChanged()
    {
        var value = Value;
        var name = GetName();
        if (value != _lastValue)
        {
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, _lastValue, value);
            _lastValue = value;
        }

        var help = GetHelpText();
        if (help != _lastHelp)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, _lastHelp, help);
            _lastHelp = help;
        }

        if (name != _lastName)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, _lastName, name);
            _lastName = name;
        }

        if (_gauge.StatusText != _lastStatus)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, _lastStatus, _gauge.StatusText);
            _lastStatus = _gauge.StatusText;
        }

        if (_gauge.EffectiveValue != _lastEffective)
        {
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.ValueProperty, _lastEffective, _gauge.EffectiveValue);
            _lastEffective = _gauge.EffectiveValue;
        }

        if (_gauge.Minimum != _lastMinimum)
        {
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MinimumProperty, _lastMinimum, _gauge.Minimum);
            _lastMinimum = _gauge.Minimum;
        }

        if (_gauge.Maximum != _lastMaximum)
        {
            RaisePropertyChangedEvent(RangeValuePatternIdentifiers.MaximumProperty, _lastMaximum, _gauge.Maximum);
            _lastMaximum = _gauge.Maximum;
        }
    }

    private sealed class RangeProvider(GaugeBase gauge) : IRangeValueProvider
    {
        public bool IsReadOnly => true;
        public double Minimum { get { VerifyReading(); return gauge.Minimum; } }
        public double Maximum { get { VerifyReading(); return gauge.Maximum; } }
        public double Value { get { VerifyReading(); return gauge.EffectiveValue!.Value; } }
        public double SmallChange => 0;
        public double LargeChange => 0;
        public void SetValue(double value) => throw new InvalidOperationException("A telemetry gauge is read-only.");

        private void VerifyReading()
        {
            if (!gauge.HasUsableReading)
            {
                throw new InvalidOperationException("This sample has no usable numeric range value.");
            }
        }
    }
}
