using System.ComponentModel;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using Avalonia.Layout;
using Dialarium.Avalonia.Controls;
using Dialarium.Avalonia.Themes;
using Dialarium.Measurements;

namespace Dialarium.Gallery.ViewModels;

public enum GallerySection
{
    Overview,
    RadialGauge,
    LinearGauge,
    DigitalDisplay,
    StatusIndicator,
}

/// <summary>The two faces of an instrument page: explaining what it can do, and configuring it.</summary>
public enum InstrumentPageMode
{
    Studio,
    Capabilities,
}

public enum GaugeScenario
{
    Custom,
    Normal,
    Warning,
    Critical,
    Missing,
    Uncertain,
    Stale,
    Bad,
    BelowRange,
    AboveRange,
    Invalid,
}

public enum GalleryBrightness
{
    Light,
    Dark,
}

public sealed record LookCategory(GaugeLookCategory? Category, int Count)
{
    public string Name => Category switch
    {
        null => "All looks",
        GaugeLookCategory.General => "General",
        GaugeLookCategory.Automotive => "Automotive",
        GaugeLookCategory.Buildings => "Buildings",
        GaugeLookCategory.Energy => "Energy",
        GaugeLookCategory.Industrial => "Industrial",
        GaugeLookCategory.Laboratory => "Laboratory",
        GaugeLookCategory.Navigation => "Navigation",
        GaugeLookCategory.Robotics => "Robotics",
        GaugeLookCategory.Water => "Water",
        _ => throw new InvalidOperationException("Unknown look category."),
    };
}

public sealed class GalleryViewModel : INotifyPropertyChanged
{
    private static readonly IReadOnlyList<LookCategory> RadialLookCategories = CreateLookCategories(GaugeLook.Radial);
    private static readonly IReadOnlyList<LookCategory> LinearLookCategories = CreateLookCategories(GaugeLook.Linear);
    private DialariumPalette _palette;
    private GalleryBrightness _brightness = GalleryBrightness.Dark;
    private GallerySection _section;
    private InstrumentPageMode _pageMode;
    private const string ExampleHint = "Updates live as you pick a look or edit any property.";
    private string _copyStatus = ExampleHint;
    private string _exampleSource = string.Empty;
    private string _navigationFilter = string.Empty;
    private IReadOnlyList<NavigationEntry> _navigationItems = NavigationEntry.All;
    private GaugeLook _selectedGaugeLook = GaugeLook.Flagship;
    private GaugeLookCategory? _lookCategory;
    private string _gaugeLabel = string.Empty;
    private GaugeScenario _gaugeScenario = GaugeScenario.Normal;
    private double _gaugeValue = 62.5;
    private bool _updatingGaugeBounds;
    private MeasurementQuality _gaugeQuality;
    private double _gaugeMinimum;
    private double _gaugeMaximum = 100;
    private double _gaugeStartAngle = 225;
    private double _gaugeSweepAngle = 270;
    private int _gaugeMajorTicks = 6;
    private bool _gaugeShowNeedle = true;
    private bool _gaugeShowValue = true;
    private GaugeValueColoring _gaugeValueColoring;
    private bool _gaugeAnimate = true;
    private double _gaugeAnimationMilliseconds = 400;
    private GaugeAnimationEasing _gaugeAnimationEasing = GaugeAnimationEasing.EaseOut;
    private bool _isGaugePlaying;
    private int _gaugeSample;
    private string _gaugeFormat = "F1";
    private string _gaugeUnit = "kPa";
    private string _gaugeReadoutNote = string.Empty;
    private Orientation _linearOrientation;
    private bool _linearDirectionReversed;
    private LinearGaugeMovementMode _linearMovementMode;
    private LinearGaugePointerStyle _linearPointerStyle;
    private LinearGaugeValueStyle _linearValueStyle;
    private double _linearOrigin = double.NaN;
    private bool _linearIsCyclic;
    private bool _gaugeShowTrail = true;
    private bool _gaugeShowPrediction = true;
    private bool _gaugeShowHistory;
    private double _gaugeSetpoint = double.NaN;
    private double _gaugeSetpointTolerance;
    private bool _gaugeSetpointAligned;

    public GalleryViewModel() => ApplyLook(_selectedGaugeLook);

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Raised after a look (or Reset) has replaced the gauge configuration, so views can drop local overrides.</summary>
    public event EventHandler? GaugeLookApplied;

    public IReadOnlyList<MeasurementQuality> Qualities { get; } = Enum.GetValues<MeasurementQuality>();
    /// <summary>Gets or sets the copyable XAML for the playground's current configuration.</summary>
    public string ExampleSource { get => _exampleSource; set => Set(ref _exampleSource, value ?? string.Empty); }
    public IReadOnlyList<GaugeScenario> GaugeScenarios { get; } = Enum.GetValues<GaugeScenario>();
    public IReadOnlyList<GaugeValueColoring> ValueColorings { get; } = Enum.GetValues<GaugeValueColoring>();
    public IReadOnlyList<GaugeAnimationEasing> AnimationEasings { get; } = Enum.GetValues<GaugeAnimationEasing>();
    public IReadOnlyList<Orientation> Orientations { get; } = Enum.GetValues<Orientation>();
    public Orientation LinearOrientation { get => _linearOrientation; set => Set(ref _linearOrientation, value); }
    public bool LinearDirectionReversed { get => _linearDirectionReversed; set => Set(ref _linearDirectionReversed, value); }
    public IReadOnlyList<LinearGaugeMovementMode> LinearMovementModes { get; } = Enum.GetValues<LinearGaugeMovementMode>();
    public IReadOnlyList<LinearGaugePointerStyle> LinearPointerStyles { get; } = Enum.GetValues<LinearGaugePointerStyle>();
    public LinearGaugeMovementMode LinearMovementMode { get => _linearMovementMode; set => Set(ref _linearMovementMode, value); }
    public LinearGaugePointerStyle LinearPointerStyle { get => _linearPointerStyle; set => Set(ref _linearPointerStyle, value); }
    public LinearGaugeValueStyle LinearValueStyle { get => _linearValueStyle; set => Set(ref _linearValueStyle, value); }
    /// <summary>The value a linear bar grows from; NaN for none.</summary>
    public double LinearOrigin { get => _linearOrigin; set => Set(ref _linearOrigin, value); }
    public bool LinearIsCyclic { get => _linearIsCyclic; set => Set(ref _linearIsCyclic, value); }
    public ObservableCollection<GaugeRange> GaugeRanges { get; } = [];
    public IReadOnlyList<GaugeLook> GaugeLooks => GaugeLook.Radial;
    public IReadOnlyList<GaugeLook> LinearGaugeLooks => GaugeLook.Linear;
    public IReadOnlyList<GaugeLook> FilteredGaugeLooks => FilterLooks(GaugeLook.Radial);
    public IReadOnlyList<GaugeLook> FilteredLinearGaugeLooks => FilterLooks(GaugeLook.Linear);
    public IReadOnlyList<LookCategory> LookCategories => IsLinearGauge ? LinearLookCategories : RadialLookCategories;
    public LookCategory? SelectedCategoryItem => LookCategories.FirstOrDefault(category => category.Category == SelectedLookCategory);

    public GaugeLookCategory? SelectedLookCategory
    {
        get => _lookCategory;
        set
        {
            if (value is { } category && !Enum.IsDefined(category))
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            if (Set(ref _lookCategory, value))
            {
                Notify(nameof(SelectedCategoryItem));
                Notify(nameof(FilteredGaugeLooks));
                Notify(nameof(FilteredLinearGaugeLooks));
            }
        }
    }

    private IReadOnlyList<GaugeLook> FilterLooks(IReadOnlyList<GaugeLook> looks) =>
        SelectedLookCategory is null
            ? looks : looks.Where(look => look.Category == SelectedLookCategory).ToArray();

    private static IReadOnlyList<LookCategory> CreateLookCategories(IReadOnlyList<GaugeLook> looks) =>
        [new(null, looks.Count),
            .. looks.GroupBy(look => look.Category)
                .Select(group => new LookCategory(group.Key, group.Count())).OrderBy(category => category.Name)];
    public IReadOnlyList<NavigationEntry> CompactNavigationItems { get; } =
        NavigationEntry.All.Where(entry => entry.IsAvailable).ToArray();
    public IReadOnlyList<NavigationEntry> Instruments { get; } =
        NavigationEntry.All.Where(entry => entry.IsInstrument).ToArray();

    public IReadOnlyList<NavigationEntry> NavigationItems
    {
        get => _navigationItems;
        private set
        {
            if (Set(ref _navigationItems, value))
            {
                Notify(nameof(HasNavigationResults));
                // A replaced item source clears the list selection; restore it when the current page is still listed.
                Notify(nameof(SelectedNavigationEntry));
            }
        }
    }

    public bool HasNavigationResults => NavigationItems.Count > 0;

    public string NavigationFilter
    {
        get => _navigationFilter;
        set
        {
            if (Set(ref _navigationFilter, value ?? string.Empty))
            {
                NavigationItems = FilterNavigation(_navigationFilter.Trim());
            }
        }
    }

    public NavigationEntry? SelectedNavigationEntry
    {
        get
        {
            foreach (var entry in NavigationEntry.All)
            {
                if (entry.IsAvailable && entry.Section == Section)
                {
                    return entry;
                }
            }

            return null;
        }
        set
        {
            if (value is { IsAvailable: true, Section: { } section })
            {
                Section = section;
            }
            else if (value is not null)
            {
                Notify();
            }
        }
    }

    public GaugeLook SelectedGaugeLook
    {
        get => _selectedGaugeLook;
        set
        {
            ArgumentNullException.ThrowIfNull(value);
            if (Set(ref _selectedGaugeLook, value))
            {
                ApplyLook(value);
            }
        }
    }

    public string LookBadgeText => SelectedGaugeLook.Name;
    public string GaugeLabel { get => _gaugeLabel; set => Set(ref _gaugeLabel, value); }

    public DialariumPalette Palette
    {
        get => _palette;
        set
        {
            if (Set(ref _palette, value))
            {
                Notify(nameof(LookBadgeText));
            }
        }
    }

    public GalleryBrightness Brightness
    {
        get => _brightness;
        set
        {
            if (Set(ref _brightness, value))
            {
                Notify(nameof(IsDark));
            }
        }
    }

    /// <summary>Backs the single light/dark switch in the title bar.</summary>
    public bool IsDark
    {
        get => Brightness == GalleryBrightness.Dark;
        set => Brightness = value ? GalleryBrightness.Dark : GalleryBrightness.Light;
    }

    public GallerySection Section
    {
        get => _section;
        set
        {
            if (Set(ref _section, value))
            {
                if (value == GallerySection.RadialGauge && !GaugeLook.Radial.Contains(SelectedGaugeLook)
                    || value == GallerySection.LinearGauge && !GaugeLook.Linear.Contains(SelectedGaugeLook))
                {
                    SelectedGaugeLook = value == GallerySection.RadialGauge ? GaugeLook.Flagship : GaugeLook.All[0];
                }

                if (value is GallerySection.LinearGauge or GallerySection.RadialGauge)
                {
                    if (!LookCategories.Any(category => category.Category == SelectedLookCategory))
                    {
                        SelectedLookCategory = null;
                    }

                    Notify(nameof(LookCategories));
                    Notify(nameof(SelectedCategoryItem));
                }

                Notify(nameof(IsOverview));
                Notify(nameof(IsRadialGauge));
                Notify(nameof(IsLinearGauge));
                Notify(nameof(IsDigitalDisplay));
                Notify(nameof(IsStatusIndicator));
                Notify(nameof(SelectedNavigationEntry));
                Notify(nameof(PageEyebrow));
                Notify(nameof(PageTitle));
                Notify(nameof(PageDescription));
                Notify(nameof(BreadcrumbTrail));
                Notify(nameof(BreadcrumbCurrent));
                CopyStatus = ExampleHint;
            }
        }
    }

    public string CopyStatus
    {
        get => _copyStatus;
        set => Set(ref _copyStatus, value);
    }

    public InstrumentPageMode PageMode
    {
        get => _pageMode;
        set
        {
            if (Set(ref _pageMode, value))
            {
                Notify(nameof(IsStudio));
                Notify(nameof(IsCapabilities));
                Notify(nameof(PageTitle));
                Notify(nameof(PageDescription));
            }
        }
    }

    public IReadOnlyList<InstrumentPageMode> PageModes { get; } = Enum.GetValues<InstrumentPageMode>();
    public bool IsStudio => PageMode == InstrumentPageMode.Studio;
    public bool IsCapabilities => PageMode == InstrumentPageMode.Capabilities;
    public bool IsOverview => Section == GallerySection.Overview;
    public bool IsRadialGauge => Section == GallerySection.RadialGauge;
    public bool IsLinearGauge => Section == GallerySection.LinearGauge;
    public bool IsDigitalDisplay => Section == GallerySection.DigitalDisplay;
    public bool IsStatusIndicator => Section == GallerySection.StatusIndicator;
    public string BreadcrumbTrail => IsOverview ? "Studio" : IsStatusIndicator ? "Studio  /  Status" : "Studio  /  Instrumentation";
    public string BreadcrumbCurrent => SelectedNavigationEntry?.Title ?? string.Empty;

    public string PageEyebrow => Section switch
    {
        GallerySection.Overview => "DIALARIUM / ENGINEERING CONTROLS",
        GallerySection.RadialGauge => "INSTRUMENTATION / RADIALGAUGE",
        GallerySection.LinearGauge => "INSTRUMENTATION / LINEARGAUGE",
        GallerySection.DigitalDisplay => "INSTRUMENTATION / DIGITALDISPLAY",
        GallerySection.StatusIndicator => "STATUS / STATUSINDICATOR",
        _ => throw new InvalidOperationException("Unknown gallery section."),
    };

    public string PageTitle => Section switch
    {
        GallerySection.Overview => "Instruments that stay calm until it matters.",
        GallerySection.RadialGauge => "RadialGauge",
        GallerySection.LinearGauge => "LinearGauge",
        GallerySection.DigitalDisplay => "DigitalDisplay",
        GallerySection.StatusIndicator => "StatusIndicator",
        _ => throw new InvalidOperationException("Unknown gallery section."),
    };

    public string PageDescription => Section switch
    {
        GallerySection.Overview => "Live Avalonia controls for vehicles, robots, plants and labs. Pick an industry, play a scenario, then customize any instrument.",
        GallerySection.RadialGauge => IsCapabilities
            ? "Each capability side by side, with and without it, and the one line of XAML that turns it on."
            : "Pick a look, play a scenario, tune any property and copy the XAML. Turn on Explain to see what each mark means.",
        GallerySection.LinearGauge => "Horizontal and vertical scales with the same looks, thresholds and quality semantics. Tune it live and copy the XAML.",
        GallerySection.DigitalDisplay => "Precise numbers with units, quality and context: a sparkline of recent history, the next ten seconds, and limits that light up only when they matter.",
        GallerySection.StatusIndicator => "Equipment states an operator reads at a glance: five lamp shapes that survive grayscale and night palettes, as dots, badges or tiles, with a halo for anything still waiting to be acknowledged.",
        _ => throw new InvalidOperationException("Unknown gallery section."),
    };

    /// <summary>Opens the first live page in the filtered navigation, if any.</summary>
    public bool OpenFirstNavigationResult()
    {
        foreach (var entry in NavigationItems)
        {
            if (entry.IsAvailable)
            {
                SelectedNavigationEntry = entry;
                return true;
            }
        }

        return false;
    }

    public GaugeScenario GaugeScenario
    {
        get => _gaugeScenario;
        set
        {
            if (Set(ref _gaugeScenario, value))
            {
                IsGaugePlaying = false;
                if (value == GaugeScenario.Custom)
                {
                    Notify(nameof(GaugeReading));
                    return;
                }

                var span = GaugeMaximum - GaugeMinimum;
                _gaugeValue = value switch
                {
                    GaugeScenario.Warning => ScenarioValue(ThresholdSeverity.Warning, 0.8),
                    GaugeScenario.Critical => ScenarioValue(ThresholdSeverity.Critical, 0.95),
                    GaugeScenario.AboveRange => GaugeMaximum + span * 0.25,
                    GaugeScenario.BelowRange => GaugeMinimum - span * 0.1,
                    _ => NormalValue(),
                };
                GaugeQuality = value switch
                {
                    GaugeScenario.Uncertain => MeasurementQuality.Uncertain,
                    GaugeScenario.Stale => MeasurementQuality.Stale,
                    GaugeScenario.Bad => MeasurementQuality.Bad,
                    _ => MeasurementQuality.Good,
                };
                Notify(nameof(GaugeValue));
                Notify(nameof(GaugeSliderValue));
                Notify(nameof(GaugeReading));
            }
        }
    }

    public double GaugeValue
    {
        get => _gaugeValue;
        set
        {
            if (_gaugeValue.Equals(value))
            {
                return;
            }

            IsGaugePlaying = false;
            var scenarioChanged = Set(ref _gaugeScenario, GaugeScenario.Custom, nameof(GaugeScenario));
            if (Set(ref _gaugeValue, value) || scenarioChanged)
            {
                Notify(nameof(GaugeSliderValue));
                Notify(nameof(GaugeReading));
            }
        }
    }

    public double GaugeSliderValue
    {
        get => Math.Clamp(GaugeValue, GaugeEditorMinimum, GaugeEditorMaximum);
        set
        {
            if (!_updatingGaugeBounds && !value.Equals(GaugeSliderValue))
            {
                GaugeValue = value;
            }
        }
    }

    public double GaugeReading => GaugeScenario switch
    {
        GaugeScenario.Missing => double.NaN,
        GaugeScenario.Invalid => double.PositiveInfinity,
        _ => GaugeValue,
    };

    public MeasurementQuality GaugeQuality { get => _gaugeQuality; set => Set(ref _gaugeQuality, value); }
    public double GaugeMinimum
    {
        get => _gaugeMinimum;
        set
        {
            if (Set(ref _gaugeMinimum, value))
            {
                NotifyEditorBounds();
            }
        }
    }

    public double GaugeMaximum
    {
        get => _gaugeMaximum;
        set
        {
            if (Set(ref _gaugeMaximum, value))
            {
                NotifyEditorBounds();
            }
        }
    }
    public double GaugeEditorMinimum => Math.Min(GaugeMinimum, GaugeMaximum) - Math.Max(1, Math.Abs(GaugeMaximum - GaugeMinimum)) * 0.2;
    public double GaugeEditorMaximum => Math.Max(GaugeMinimum, GaugeMaximum) + Math.Max(1, Math.Abs(GaugeMaximum - GaugeMinimum)) * 0.4;
    public double GaugeStartAngle { get => _gaugeStartAngle; set => Set(ref _gaugeStartAngle, value); }
    public double GaugeSweepAngle
    {
        get => _gaugeSweepAngle;
        set
        {
            if (Set(ref _gaugeSweepAngle, value))
            {
                Notify(nameof(GaugeSweepMagnitude));
                Notify(nameof(GaugeCounterClockwise));
            }
        }
    }
    public double GaugeSweepMagnitude { get => Math.Abs(GaugeSweepAngle); set => GaugeSweepAngle = GaugeCounterClockwise ? -value : value; }
    public bool GaugeCounterClockwise { get => GaugeSweepAngle < 0; set => GaugeSweepAngle = Math.Abs(GaugeSweepAngle) * (value ? -1 : 1); }
    public int GaugeMajorTicks { get => _gaugeMajorTicks; set => Set(ref _gaugeMajorTicks, value); }
    public bool GaugeShowNeedle { get => _gaugeShowNeedle; set => Set(ref _gaugeShowNeedle, value); }
    public bool GaugeShowValue { get => _gaugeShowValue; set => Set(ref _gaugeShowValue, value); }
    public bool GaugeShowTrail { get => _gaugeShowTrail; set => Set(ref _gaugeShowTrail, value); }
    public bool GaugeShowPrediction { get => _gaugeShowPrediction; set => Set(ref _gaugeShowPrediction, value); }
    public bool GaugeShowHistory { get => _gaugeShowHistory; set => Set(ref _gaugeShowHistory, value); }
    public double GaugeSetpoint { get => _gaugeSetpoint; set => Set(ref _gaugeSetpoint, value); }
    public double GaugeSetpointTolerance { get => _gaugeSetpointTolerance; set => Set(ref _gaugeSetpointTolerance, value); }
    public bool GaugeSetpointAligned { get => _gaugeSetpointAligned; set => Set(ref _gaugeSetpointAligned, value); }
    public GaugeValueColoring GaugeValueColoring { get => _gaugeValueColoring; set => Set(ref _gaugeValueColoring, value); }
    public bool GaugeAnimate { get => _gaugeAnimate; set => Set(ref _gaugeAnimate, value); }
    public GaugeAnimationEasing GaugeAnimationEasing { get => _gaugeAnimationEasing; set => Set(ref _gaugeAnimationEasing, value); }
    public double GaugeAnimationMilliseconds
    {
        get => _gaugeAnimationMilliseconds;
        set
        {
            if (Set(ref _gaugeAnimationMilliseconds, value))
            {
                Notify(nameof(GaugeAnimationDuration));
            }
        }
    }
    public TimeSpan GaugeAnimationDuration => TimeSpan.FromMilliseconds(GaugeAnimationMilliseconds);
    public string GaugeFormat { get => _gaugeFormat; set => Set(ref _gaugeFormat, value); }
    public string GaugeUnit { get => _gaugeUnit; set => Set(ref _gaugeUnit, value); }
    public string GaugeReadoutNote { get => _gaugeReadoutNote; set => Set(ref _gaugeReadoutNote, value ?? string.Empty); }

    public bool IsGaugePlaying
    {
        get => _isGaugePlaying;
        set
        {
            if (Set(ref _isGaugePlaying, value))
            {
                Notify(nameof(GaugePlaybackText));
            }
        }
    }

    public string GaugePlaybackText => IsGaugePlaying ? "Pause" : "Play";
    public string GaugeSimulationPosition => $"Sample {_gaugeSample:D4} / 20 Hz playback / deterministic local signal";

    public void AdvanceGauge()
    {
        _gaugeSample = checked(_gaugeSample + 1);
        Set(ref _gaugeScenario, GaugeScenario.Custom, nameof(GaugeScenario));
        var progress = IsLinearGauge && LinearIsCyclic
            ? ((_gaugeSample / 180.0 + (SelectedGaugeLook.Value - GaugeMinimum) / (GaugeMaximum - GaugeMinimum)) % 1 + 1) % 1
            : 0.5 + 0.45 * Math.Sin(_gaugeSample * 0.05 * 0.65);
        Set(ref _gaugeValue, GaugeMinimum + (GaugeMaximum - GaugeMinimum) * progress, nameof(GaugeValue));
        Notify(nameof(GaugeSliderValue));
        Notify(nameof(GaugeReading));
        Notify(nameof(GaugeSimulationPosition));
    }

    /// <summary>Adds a warning zone just above the current scale so it is visible and easy to drag into place.</summary>
    public GaugeRange AddGaugeRange()
    {
        var span = Math.Max(1, Math.Abs(GaugeMaximum - GaugeMinimum) * 0.2);
        var range = new GaugeRange
        {
            From = GaugeMaximum - span,
            To = GaugeMaximum,
            Severity = ThresholdSeverity.Warning,
            Label = "New zone",
        };
        GaugeRanges.Add(range);
        return range;
    }

    public void RemoveGaugeRange(GaugeRange range) => GaugeRanges.Remove(range);

    /// <summary>Restores the selected look and the default motion settings, and rewinds playback.</summary>
    public void ResetGauge()
    {
        GaugeAnimate = true;
        GaugeAnimationMilliseconds = 400;
        GaugeAnimationEasing = GaugeAnimationEasing.EaseOut;
        ApplyLook(SelectedGaugeLook);
    }

    private void ApplyLook(GaugeLook look)
    {
        LinearOrientation = look.LinearOrientation;
        LinearDirectionReversed = look.LinearDirectionReversed;
        LinearIsCyclic = look.IsCyclic;
        LinearMovementMode = look.LinearMovementMode;
        LinearPointerStyle = look.LinearPointerStyle;
        LinearValueStyle = look.LinearValueStyle;
        LinearOrigin = look.LinearOrigin;
        IsGaugePlaying = false;
        _gaugeSample = 0;
        Palette = look.Palette;
        GaugeLabel = look.Label;
        GaugeUnit = look.Unit;
        GaugeReadoutNote = string.Empty;
        GaugeFormat = look.Format;
        GaugeMinimum = look.Minimum;
        GaugeMaximum = look.Maximum;
        GaugeStartAngle = look.StartAngle;
        GaugeSweepAngle = look.SweepAngle;
        GaugeMajorTicks = look.MajorTicks;
        GaugeShowNeedle = look.ShowNeedle;
        GaugeShowValue = true;
        GaugeValueColoring = look.ValueColoring;
        GaugeShowTrail = true;
        GaugeShowPrediction = true;
        GaugeShowHistory = look.ShowHistory;
        GaugeSetpoint = look.Setpoint;
        GaugeSetpointTolerance = look.SetpointTolerance;
        GaugeSetpointAligned = look.SetpointAligned;
        GaugeQuality = MeasurementQuality.Good;
        GaugeRanges.Clear();
        foreach (var range in look.CreateRanges())
        {
            GaugeRanges.Add(range);
        }

        Set(ref _gaugeScenario, GaugeScenario.Normal, nameof(GaugeScenario));
        Set(ref _gaugeValue, look.Value, nameof(GaugeValue));
        Notify(nameof(GaugeSliderValue));
        Notify(nameof(GaugeReading));
        Notify(nameof(GaugeSimulationPosition));
        Notify(nameof(LookBadgeText));
        GaugeLookApplied?.Invoke(this, EventArgs.Empty);
    }

    private double NormalValue()
    {
        var value = SelectedGaugeLook.Value;
        var low = Math.Min(GaugeMinimum, GaugeMaximum);
        var high = Math.Max(GaugeMinimum, GaugeMaximum);
        return value >= low && value <= high ? value : GaugeMinimum + (GaugeMaximum - GaugeMinimum) * 0.625;
    }

    private static NavigationEntry[] FilterNavigation(string query)
    {
        var result = new List<NavigationEntry>();
        NavigationEntry? header = null;
        foreach (var entry in NavigationEntry.All)
        {
            if (entry.IsHeader)
            {
                header = entry;
                continue;
            }

            if (query.Length > 0 && !entry.Matches(query))
            {
                continue;
            }

            if (header is not null && header.Group == entry.Group && !result.Contains(header))
            {
                result.Add(header);
            }

            result.Add(entry);
        }

        return [.. result];
    }

    private double ScenarioValue(ThresholdSeverity severity, double fallback)
    {
        foreach (var range in GaugeRanges)
        {
            if (range.Severity == severity)
            {
                return range.From + (range.To - range.From) * 0.5;
            }
        }

        return GaugeMinimum + (GaugeMaximum - GaugeMinimum) * fallback;
    }

    private void NotifyEditorBounds()
    {
        // Updating slider bounds must not write a coerced thumb position back to the raw reading.
        _updatingGaugeBounds = true;
        try
        {
            Notify(nameof(GaugeEditorMinimum));
            Notify(nameof(GaugeEditorMaximum));
            Notify(nameof(GaugeSliderValue));
        }
        finally
        {
            _updatingGaugeBounds = false;
        }
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        Notify(name);
        return true;
    }

    private void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
