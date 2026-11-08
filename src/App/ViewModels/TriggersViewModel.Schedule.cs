using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// Schedule editor part of the trigger page: the three input modes (builder, natural language and
/// raw cron) all write into <see cref="TriggersViewModel.CronExpression"/>, which stays the only
/// value that is stored and scheduled.
/// </summary>
public sealed partial class TriggersViewModel
{
    private static readonly ScheduleFrequency[] Frequencies =
    [
        ScheduleFrequency.Minutes,
        ScheduleFrequency.Hourly,
        ScheduleFrequency.Daily,
        ScheduleFrequency.Weekly,
        ScheduleFrequency.Monthly,
    ];

    private readonly IScheduleExpressionParser _scheduleParser;
    private readonly bool[] _builderDays = [false, true, true, true, true, true, false];

    private ScheduleInputMode _scheduleMode = ScheduleInputMode.Simple;
    private ScheduleFrequency _frequency = ScheduleFrequency.Daily;
    private string _naturalInput = string.Empty;
    private string _naturalErrorKey = string.Empty;
    private int _builderIntervalMinutes = 15;
    private int _builderHour = 9;
    private int _builderMinute = 0;
    private int _builderDayOfMonth = 1;
    private bool _isApplyingBuilder;

    /// <summary>Gets the localized heading of the schedule section.</summary>
    public string ScheduleModeHeading => _localization["Trigger.Mode.Heading"];

    /// <summary>Gets the localized label of the "builder" mode.</summary>
    public string ScheduleModeSimpleLabel => _localization["Trigger.Mode.Simple"];

    /// <summary>Gets the localized label of the "natural language" mode.</summary>
    public string ScheduleModeNaturalLabel => _localization["Trigger.Mode.Natural"];

    /// <summary>Gets the localized label of the "cron" mode.</summary>
    public string ScheduleModeCronLabel => _localization["Trigger.Mode.Cron"];

    /// <summary>Gets the localized label of the natural language input.</summary>
    public string NaturalLabel => _localization["Trigger.Natural.Label"];

    /// <summary>Gets the localized hint of the natural language input.</summary>
    public string NaturalHint => _localization["Trigger.Natural.Hint"];

    /// <summary>Gets the localized cron field label.</summary>
    public string CronLabel => _localization["Trigger.Cron"];

    /// <summary>Gets the localized hint of the cron field.</summary>
    public string CronHint => _localization["Trigger.CronHint"];

    /// <summary>Gets the localized examples offered in the natural language mode.</summary>
    public IReadOnlyList<string> NaturalExamples { get; } =
    [
        "Trigger.Natural.Example.Weekdays",
        "Trigger.Natural.Example.Daily",
        "Trigger.Natural.Example.Minutes",
    ];

    /// <summary>Gets the localized example texts, resolved lazily so a culture switch is picked up.</summary>
    public ObservableCollection<string> ScheduleExamples { get; } = [];

    /// <summary>
    /// Gets or sets the selected input mode; the index keeps the selector stable even when a
    /// localized label is missing.
    /// </summary>
    public int ScheduleModeIndex
    {
        get => (int)_scheduleMode;
        set
        {
            var mode = (ScheduleInputMode)Math.Clamp(value, 0, 2);
            if (_scheduleMode == mode)
            {
                return;
            }

            _scheduleMode = mode;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsSimpleMode));
            OnPropertyChanged(nameof(IsNaturalMode));
            OnPropertyChanged(nameof(IsCronMode));
        }
    }

    /// <summary>Gets a value indicating whether the builder mode is selected.</summary>
    public bool IsSimpleMode => _scheduleMode == ScheduleInputMode.Simple;

    /// <summary>Gets a value indicating whether the natural language mode is selected.</summary>
    public bool IsNaturalMode => _scheduleMode == ScheduleInputMode.Natural;

    /// <summary>Gets a value indicating whether the raw cron mode is selected.</summary>
    public bool IsCronMode => _scheduleMode == ScheduleInputMode.Cron;

    /// <summary>Gets the localized label of the frequency picker.</summary>
    public string FrequencyLabel => _localization["Trigger.Builder.Frequency"];

    /// <summary>Gets the localized label of the interval field.</summary>
    public string BuilderIntervalLabel => _localization["Trigger.Builder.Interval"];

    /// <summary>Gets the localized label of the hour field.</summary>
    public string BuilderHourLabel => _localization["Trigger.Builder.Hour"];

    /// <summary>Gets the localized label of the minute field.</summary>
    public string BuilderMinuteLabel => _localization["Trigger.Builder.Minute"];

    /// <summary>Gets the localized label of the weekday picker.</summary>
    public string BuilderDaysLabel => _localization["Trigger.Builder.Days"];

    /// <summary>Gets the localized label of the day-of-month field.</summary>
    public string BuilderDayOfMonthLabel => _localization["Trigger.Builder.DayOfMonth"];

    /// <summary>Gets the localized hint of the day-of-month field.</summary>
    public string BuilderDayOfMonthHint => _localization["Trigger.Builder.DayOfMonthHint"];

    /// <summary>Gets the localized frequency labels in the order of <see cref="Frequencies"/>.</summary>
    public ObservableCollection<string> FrequencyOptions { get; } = [];

    /// <summary>Gets the localized weekday labels, Sunday first.</summary>
    public ObservableCollection<string> DayOptions { get; } = [];

    /// <summary>Gets or sets the selected frequency as an index.</summary>
    public int FrequencyIndex
    {
        get => Array.IndexOf(Frequencies, _frequency);
        set
        {
            var index = Math.Clamp(value, 0, Frequencies.Length - 1);
            if (Frequencies[index] == _frequency)
            {
                return;
            }

            _frequency = Frequencies[index];
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsFrequencyMinutes));
            OnPropertyChanged(nameof(IsFrequencyHourly));
            OnPropertyChanged(nameof(IsFrequencyDaily));
            OnPropertyChanged(nameof(IsFrequencyWeekly));
            OnPropertyChanged(nameof(IsFrequencyMonthly));
            OnPropertyChanged(nameof(ShowsBuilderTime));
            ApplyBuilder();
        }
    }

    /// <summary>Gets a value indicating whether the interval field is shown.</summary>
    public bool IsFrequencyMinutes => _frequency == ScheduleFrequency.Minutes;

    /// <summary>Gets a value indicating whether the minute-only field is shown.</summary>
    public bool IsFrequencyHourly => _frequency == ScheduleFrequency.Hourly;

    /// <summary>Gets a value indicating whether the daily preset is selected.</summary>
    public bool IsFrequencyDaily => _frequency == ScheduleFrequency.Daily;

    /// <summary>Gets a value indicating whether the weekday picker is shown.</summary>
    public bool IsFrequencyWeekly => _frequency == ScheduleFrequency.Weekly;

    /// <summary>Gets a value indicating whether the day-of-month field is shown.</summary>
    public bool IsFrequencyMonthly => _frequency == ScheduleFrequency.Monthly;

    /// <summary>Gets a value indicating whether the time pickers are relevant.</summary>
    public bool ShowsBuilderTime => _frequency != ScheduleFrequency.Minutes;

    /// <summary>Gets or sets the interval of the "every few minutes" preset.</summary>
    public int BuilderIntervalMinutes
    {
        get => _builderIntervalMinutes;
        set
        {
            if (SetProperty(ref _builderIntervalMinutes, Math.Clamp(value, 1, 59)))
            {
                ApplyBuilder();
            }
        }
    }

    /// <summary>Gets or sets the hour of the builder presets.</summary>
    public int BuilderHour
    {
        get => _builderHour;
        set
        {
            if (SetProperty(ref _builderHour, Math.Clamp(value, 0, 23)))
            {
                ApplyBuilder();
            }
        }
    }

    /// <summary>Gets or sets the minute of the builder presets.</summary>
    public int BuilderMinute
    {
        get => _builderMinute;
        set
        {
            if (SetProperty(ref _builderMinute, Math.Clamp(value, 0, 59)))
            {
                ApplyBuilder();
            }
        }
    }

    /// <summary>Gets or sets the day of the month of the monthly preset.</summary>
    public int BuilderDayOfMonth
    {
        get => _builderDayOfMonth;
        set
        {
            if (SetProperty(ref _builderDayOfMonth, Math.Clamp(value, 1, 28)))
            {
                ApplyBuilder();
            }
        }
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Sundays.</summary>
    public bool IsSunday
    {
        get => _builderDays[0];
        set => SetBuilderDay(0, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Mondays.</summary>
    public bool IsMonday
    {
        get => _builderDays[1];
        set => SetBuilderDay(1, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Tuesdays.</summary>
    public bool IsTuesday
    {
        get => _builderDays[2];
        set => SetBuilderDay(2, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Wednesdays.</summary>
    public bool IsWednesday
    {
        get => _builderDays[3];
        set => SetBuilderDay(3, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Thursdays.</summary>
    public bool IsThursday
    {
        get => _builderDays[4];
        set => SetBuilderDay(4, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Fridays.</summary>
    public bool IsFriday
    {
        get => _builderDays[5];
        set => SetBuilderDay(5, value);
    }

    /// <summary>Gets or sets a value indicating whether the rule runs on Saturdays.</summary>
    public bool IsSaturday
    {
        get => _builderDays[6];
        set => SetBuilderDay(6, value);
    }

    /// <summary>Gets or sets the text of the natural language input.</summary>
    public string NaturalInput
    {
        get => _naturalInput;
        set
        {
            if (!SetProperty(ref _naturalInput, value))
            {
                return;
            }

            ApplyNaturalInput();
        }
    }

    /// <summary>Gets a value indicating whether the last natural language input was rejected.</summary>
    public bool HasNaturalError => !string.IsNullOrEmpty(_naturalErrorKey);

    /// <summary>Gets the localized error of the last natural language input, or an empty string.</summary>
    public string NaturalError => HasNaturalError ? _localization[_naturalErrorKey] : string.Empty;

    /// <summary>Gets the localized, human readable description of the current expression.</summary>
    public string DescriptionText => string.IsNullOrWhiteSpace(CronExpression)
        ? string.Empty
        : ScheduleDescriptionFormatter.Format(CronExpression, _localization);

    /// <summary>Takes over one of the example descriptions into the input field.</summary>
    /// <param name="example">The example text that was clicked.</param>
    [RelayCommand]
    private void UseExample(string? example)
    {
        if (!string.IsNullOrWhiteSpace(example))
        {
            NaturalInput = example;
        }
    }

    private void SetBuilderDay(int day, bool value)
    {
        if (_builderDays[day] == value)
        {
            return;
        }

        _builderDays[day] = value;
        OnPropertyChanged(DayPropertyName(day));
        ApplyBuilder();
    }

    private static string DayPropertyName(int day) => day switch
    {
        0 => nameof(IsSunday),
        1 => nameof(IsMonday),
        2 => nameof(IsTuesday),
        3 => nameof(IsWednesday),
        4 => nameof(IsThursday),
        5 => nameof(IsFriday),
        _ => nameof(IsSaturday),
    };

    private void ApplyBuilder()
    {
        if (_isApplyingBuilder || !IsSimpleMode)
        {
            return;
        }

        var days = Enumerable
            .Range(0, 7)
            .Where(day => _builderDays[day])
            .Select(day => (DayOfWeek)day)
            .ToList();

        _isApplyingBuilder = true;
        try
        {
            CronExpression = ScheduleBuilder.Build(
                _frequency,
                _builderIntervalMinutes,
                _builderHour,
                _builderMinute,
                days,
                _builderDayOfMonth);
        }
        finally
        {
            _isApplyingBuilder = false;
        }
    }

    private void ApplyNaturalInput()
    {
        if (!IsNaturalMode)
        {
            return;
        }

        var result = _scheduleParser.Parse(_naturalInput, CultureInfo.CurrentCulture);
        _naturalErrorKey = result.IsSuccess ? string.Empty : result.FailureKey ?? "Trigger.Natural.Error.Unknown";

        if (result.IsSuccess && result.CronExpression is not null)
        {
            CronExpression = result.CronExpression;
        }

        OnPropertyChanged(nameof(HasNaturalError));
        OnPropertyChanged(nameof(NaturalError));
    }

    /// <summary>Rebuilds the localized lists and labels after a culture switch.</summary>
    private void RefreshScheduleLocalizedText()
    {
        FrequencyOptions.Clear();
        foreach (var frequency in Frequencies)
        {
            FrequencyOptions.Add(_localization[FrequencyLabelKey(frequency)]);
        }

        DayOptions.Clear();
        for (var day = 0; day < 7; day++)
        {
            DayOptions.Add(ScheduleDescriptionFormatter.DayName(day, _localization));
        }

        ScheduleExamples.Clear();
        foreach (var key in NaturalExamples)
        {
            ScheduleExamples.Add(_localization[key]);
        }

        OnPropertyChanged(nameof(ScheduleModeHeading));
        OnPropertyChanged(nameof(ScheduleModeSimpleLabel));
        OnPropertyChanged(nameof(ScheduleModeNaturalLabel));
        OnPropertyChanged(nameof(ScheduleModeCronLabel));
        OnPropertyChanged(nameof(NaturalLabel));
        OnPropertyChanged(nameof(NaturalHint));
        OnPropertyChanged(nameof(CronLabel));
        OnPropertyChanged(nameof(CronHint));
        OnPropertyChanged(nameof(FrequencyLabel));
        OnPropertyChanged(nameof(BuilderIntervalLabel));
        OnPropertyChanged(nameof(BuilderHourLabel));
        OnPropertyChanged(nameof(BuilderMinuteLabel));
        OnPropertyChanged(nameof(BuilderDaysLabel));
        OnPropertyChanged(nameof(BuilderDayOfMonthLabel));
        OnPropertyChanged(nameof(BuilderDayOfMonthHint));
        OnPropertyChanged(nameof(DescriptionText));
        OnPropertyChanged(nameof(NaturalError));
    }

    private static string FrequencyLabelKey(ScheduleFrequency frequency) => frequency switch
    {
        ScheduleFrequency.Minutes => "Trigger.Builder.Minutes",
        ScheduleFrequency.Hourly => "Trigger.Builder.Hourly",
        ScheduleFrequency.Daily => "Trigger.Builder.Daily",
        ScheduleFrequency.Weekly => "Trigger.Builder.Weekly",
        _ => "Trigger.Builder.Monthly",
    };

    /// <summary>Restores the editor defaults of the schedule section.</summary>
    private void ResetScheduleEditor()
    {
        _scheduleMode = ScheduleInputMode.Simple;
        _frequency = ScheduleFrequency.Daily;
        _naturalInput = string.Empty;
        _naturalErrorKey = string.Empty;
        _builderIntervalMinutes = 15;
        _builderHour = 9;
        _builderMinute = 0;
        _builderDayOfMonth = 1;

        _builderDays[0] = false;
        _builderDays[1] = true;
        _builderDays[2] = true;
        _builderDays[3] = true;
        _builderDays[4] = true;
        _builderDays[5] = true;
        _builderDays[6] = false;

        OnPropertyChanged(nameof(ScheduleModeIndex));
        OnPropertyChanged(nameof(IsSimpleMode));
        OnPropertyChanged(nameof(IsNaturalMode));
        OnPropertyChanged(nameof(IsCronMode));
        OnPropertyChanged(nameof(FrequencyIndex));
        OnPropertyChanged(nameof(IsFrequencyMinutes));
        OnPropertyChanged(nameof(IsFrequencyHourly));
        OnPropertyChanged(nameof(IsFrequencyDaily));
        OnPropertyChanged(nameof(IsFrequencyWeekly));
        OnPropertyChanged(nameof(IsFrequencyMonthly));
        OnPropertyChanged(nameof(ShowsBuilderTime));
        OnPropertyChanged(nameof(BuilderIntervalMinutes));
        OnPropertyChanged(nameof(BuilderHour));
        OnPropertyChanged(nameof(BuilderMinute));
        OnPropertyChanged(nameof(BuilderDayOfMonth));
        OnPropertyChanged(nameof(NaturalInput));
        OnPropertyChanged(nameof(HasNaturalError));
        OnPropertyChanged(nameof(NaturalError));
    }

    /// <summary>
    /// Mirrors a stored expression into the builder presets where the shape is recognised, so an
    /// existing rule opens with sensible pickers instead of silently resetting to the defaults.
    /// </summary>
    private void SyncScheduleEditorFromCron()
    {
        _isApplyingBuilder = true;
        try
        {
            var description = CronDescriber.Describe(CronExpression);

            switch (description.Key)
            {
                case "Schedule.Describe.EveryMinutes":
                    _frequency = ScheduleFrequency.Minutes;
                    _builderIntervalMinutes = ReadInt(description, 0, 15);
                    break;
                case "Schedule.Describe.Hourly":
                    _frequency = ScheduleFrequency.Hourly;
                    _builderMinute = ReadInt(description, 0, 0);
                    break;
                case "Schedule.Describe.Daily":
                    _frequency = ScheduleFrequency.Daily;
                    _builderHour = ReadInt(description, 0, 9);
                    _builderMinute = ReadInt(description, 1, 0);
                    break;
                case "Schedule.Describe.Monthly":
                    _frequency = ScheduleFrequency.Monthly;
                    _builderDayOfMonth = ReadInt(description, 0, 1);
                    _builderHour = ReadInt(description, 1, 9);
                    _builderMinute = ReadInt(description, 2, 0);
                    break;
                case "Schedule.Describe.Weekly":
                    _frequency = ScheduleFrequency.Weekly;
                    _builderHour = ReadInt(description, 1, 9);
                    _builderMinute = ReadInt(description, 2, 0);

                    for (var day = 0; day < 7; day++)
                    {
                        _builderDays[day] = description.Days.Contains(day);
                    }

                    break;
                default:
                    return;
            }
        }
        finally
        {
            _isApplyingBuilder = false;
        }

        OnPropertyChanged(nameof(FrequencyIndex));
        OnPropertyChanged(nameof(IsFrequencyMinutes));
        OnPropertyChanged(nameof(IsFrequencyHourly));
        OnPropertyChanged(nameof(IsFrequencyDaily));
        OnPropertyChanged(nameof(IsFrequencyWeekly));
        OnPropertyChanged(nameof(IsFrequencyMonthly));
        OnPropertyChanged(nameof(ShowsBuilderTime));
        OnPropertyChanged(nameof(BuilderIntervalMinutes));
        OnPropertyChanged(nameof(BuilderHour));
        OnPropertyChanged(nameof(BuilderMinute));
        OnPropertyChanged(nameof(BuilderDayOfMonth));
        OnPropertyChanged(nameof(IsSunday));
        OnPropertyChanged(nameof(IsMonday));
        OnPropertyChanged(nameof(IsTuesday));
        OnPropertyChanged(nameof(IsWednesday));
        OnPropertyChanged(nameof(IsThursday));
        OnPropertyChanged(nameof(IsFriday));
        OnPropertyChanged(nameof(IsSaturday));
    }

    private static int ReadInt(ScheduleDescription description, int index, int fallback) =>
        description.Arguments.Count > index
        && int.TryParse(description.Arguments[index], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : fallback;
}
