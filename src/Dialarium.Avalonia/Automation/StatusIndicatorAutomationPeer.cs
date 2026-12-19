using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Automation;

/// <summary>
/// Exposes a status indicator as one read-only text element: the label as its name, the state word (with the attention
/// phrase) as its value and item status, and the detail line as help text. The lamp's shapes are not separate elements.
/// </summary>
internal sealed class StatusIndicatorAutomationPeer : ControlAutomationPeer, IValueProvider
{
    private readonly StatusIndicator _indicator;
    private string _lastName;
    private string _lastValue;
    private string? _lastHelp;

    public StatusIndicatorAutomationPeer(StatusIndicator indicator) : base(indicator)
    {
        _indicator = indicator;
        _lastName = GetName();
        _lastValue = Value;
        _lastHelp = GetHelpText();
    }

    public bool IsReadOnly => true;

    public string Value
    {
        get
        {
            var strings = _indicator.Strings ?? StatusStrings.Default;
            return _indicator.RequiresAttention
                ? $"{_indicator.EffectiveStateText}, {strings.Attention}"
                : _indicator.EffectiveStateText;
        }
    }

    public void SetValue(string? value) => throw new InvalidOperationException("A status indicator is read-only.");

    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;

    protected override string? GetNameCore()
    {
        var name = base.GetNameCore();
        if (!string.IsNullOrWhiteSpace(name))
        {
            return name;
        }

        return string.IsNullOrWhiteSpace(_indicator.Label) ? _indicator.EffectiveStateText : _indicator.Label;
    }

    protected override string? GetHelpTextCore()
    {
        // The tooltip repeats the whole description; help text carries only what the name and status do not.
        var help = AutomationProperties.GetHelpText(_indicator);
        return string.IsNullOrWhiteSpace(help) ? _indicator.HasDetail ? _indicator.Detail : null : help;
    }

    protected override string? GetItemStatusCore() => Value;

    protected override bool IsContentElementCore() => true;

    protected override bool IsControlElementCore() => true;

    protected override IReadOnlyList<AutomationPeer> GetChildrenCore() => [];

    public void NotifyStateChanged()
    {
        var name = GetName();
        if (name != _lastName)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.NameProperty, _lastName, name);
            _lastName = name;
        }

        var value = Value;
        if (value != _lastValue)
        {
            RaisePropertyChangedEvent(ValuePatternIdentifiers.ValueProperty, _lastValue, value);
            RaisePropertyChangedEvent(AutomationElementIdentifiers.ItemStatusProperty, _lastValue, value);
            _lastValue = value;
        }

        var help = GetHelpText();
        if (help != _lastHelp)
        {
            RaisePropertyChangedEvent(AutomationElementIdentifiers.HelpTextProperty, _lastHelp, help);
            _lastHelp = help;
        }
    }
}
