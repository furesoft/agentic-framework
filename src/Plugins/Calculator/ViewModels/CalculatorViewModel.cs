using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Example.Calculator.Services;

namespace Example.Calculator.ViewModels;

/// <summary>
/// Drives the calculator page the plugin contributes.
/// </summary>
public sealed partial class CalculatorViewModel : ObservableObject
{
    private readonly ILocalizationService? _localization;
    private string _expression = string.Empty;
    private string _result = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="CalculatorViewModel"/> class.</summary>
    public CalculatorViewModel()
    {
        _localization = LocalizationLocator.Current;

        if (_localization is not null)
        {
            _localization.CultureChanged += OnCultureChanged;
        }
    }

    /// <summary>Expression the user typed.</summary>
    public string Expression
    {
        get => _expression;
        set => SetProperty(ref _expression, value);
    }

    /// <summary>Result of the last calculation or the error message.</summary>
    public string Result
    {
        get => _result;
        private set => SetProperty(ref _result, value);
    }

    /// <summary>Localized label of the expression box.</summary>
    public string ExpressionLabel => Localization.Get("Plugins.Example.Calculator.ExpressionLabel", "Expression");

    /// <summary>Localized placeholder of the expression box.</summary>
    public string Placeholder => Localization.Get("Plugins.Example.Calculator.ExpressionPlaceholder", "2 + 2 * (3 - 1)");

    /// <summary>Localized caption of the calculate button.</summary>
    public string CalculateLabel => Localization.Get("Plugins.Example.Calculator.Calculate", "Calculate");

    /// <summary>Localized label of the result line.</summary>
    public string ResultLabel => Localization.Get("Plugins.Example.Calculator.ResultLabel", "Result");

    /// <summary>Localized hint shown below the input.</summary>
    public string Hint => Localization.Get("Plugins.Example.Calculator.Hint", "Supports + - * / and brackets.");

    /// <summary>Evaluates the current expression.</summary>
    [RelayCommand]
    private void Calculate()
    {
        if (ExpressionEvaluator.TryEvaluate(Expression, out var value, out var error))
        {
            Result = ExpressionEvaluator.Format(value);
            return;
        }

        Result = string.Format(
            System.Globalization.CultureInfo.CurrentCulture,
            Localization.Get("Plugins.Example.Calculator.Error", "Error: {0}"),
            error);
    }

    private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
    {
        OnPropertyChanged(nameof(ExpressionLabel));
        OnPropertyChanged(nameof(Placeholder));
        OnPropertyChanged(nameof(CalculateLabel));
        OnPropertyChanged(nameof(ResultLabel));
        OnPropertyChanged(nameof(Hint));
    }
}
