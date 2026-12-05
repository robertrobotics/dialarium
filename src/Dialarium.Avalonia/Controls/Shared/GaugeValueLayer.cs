using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Dialarium.Avalonia.Controls;

namespace Dialarium.Avalonia.Rendering;

internal abstract class GaugeValueLayer : Control
{
    internal static readonly StyledProperty<double> ProgressProperty =
        AvaloniaProperty.Register<GaugeValueLayer, double>(nameof(Progress));
    private DoubleTransition? _transition;
    private GaugeAnimationEasing? _transitionEasing;

    internal double Progress => GetValue(ProgressProperty);
    protected bool HasReading { get; private set; }

    public void UpdateReading(double progress, bool visible, bool animate, TimeSpan duration, GaugeAnimationEasing easing)
    {
        if (!animate || !HasReading || !visible || duration == TimeSpan.Zero)
        {
            Stop();
        }
        else
        {
            if (_transition is null || _transition.Duration != duration)
            {
                _transition = new DoubleTransition { Property = ProgressProperty, Duration = duration };
                _transitionEasing = null;
                Transitions = new Transitions { _transition };
            }

            if (_transitionEasing != easing)
            {
                _transition.Easing = easing switch
                {
                    GaugeAnimationEasing.Linear => new LinearEasing(),
                    GaugeAnimationEasing.EaseOut => new CubicEaseOut(),
                    _ => throw new ArgumentOutOfRangeException(nameof(easing), easing, "Unknown gauge animation easing."),
                };
                _transitionEasing = easing;
            }
        }

        HasReading = visible;
        // Retarget the base value, not the current animation-priority value.
        SetValue(ProgressProperty, progress);
        InvalidateVisual();
    }

    public void Stop()
    {
        Transitions = null;
        _transition = null;
        _transitionEasing = null;
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ProgressProperty)
        {
            UpdateGeometry();
            InvalidateVisual();
        }
    }

    protected abstract void UpdateGeometry();
}
