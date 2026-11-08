using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.Composition;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using Example.Calculator.Services;
using Example.Calculator.ViewModels;
using Microsoft.SemanticKernel;

namespace Example.Calculator;

/// <summary>
/// Example plugin that combines agent functions with a page of its own.
/// </summary>
/// <remarks>
/// Both contracts are exported by the same class; the host discovers it once and wires the kernel
/// functions and the navigation entry together, so deactivating the package removes both.
/// </remarks>
[Export(typeof(IAgentWorkspacePlugin))]
[Export(typeof(IAgentPlugin))]
[Export(typeof(IUiPlugin))]
public sealed class CalculatorPlugin : IAgentPlugin, IUiPlugin
{
    private static readonly IReadOnlyList<PluginViewContribution> Pages =
    [
        new PluginViewContribution("example.calculator.page", typeof(CalculatorViewModel))
        {
            Title = Localization.Get("Plugins.Example.Calculator.Title", "Calculator"),
            IconKey = "Calculator",
            Description = Localization.Get(
                "Plugins.Example.Calculator.PageDescription",
                "Evaluates simple arithmetic expressions."),
            SortOrder = 500,
        },
    ];

    /// <inheritdoc />
    public string Id => "example.calculator";

    /// <inheritdoc />
    public string Name => Localization.Get("Plugins.Example.Calculator.Name", "Calculator");

    /// <inheritdoc />
    public string? Version => typeof(CalculatorPlugin).Assembly.GetName().Version?.ToString(3);

    /// <inheritdoc />
    public string? Author => "Avalonia Agent Workspace";

    /// <inheritdoc />
    public string? Description => Localization.Get(
        "Plugins.Example.Calculator.Description",
        "Calculates arithmetic expressions and ships its own page.");

    /// <inheritdoc />
    public object AgentFunctions => this;

    /// <inheritdoc />
    public IReadOnlyList<PluginViewContribution> Views => Pages;

    /// <summary>Evaluates an arithmetic expression.</summary>
    /// <param name="expression">Expression such as <c>2 + 3 * (4 - 1)</c>.</param>
    [KernelFunction("calculate")]
    [Description("Evaluates an arithmetic expression with the operators + - * / and brackets and returns the result.")]
    public string Calculate(string expression)
    {
        if (ExpressionEvaluator.TryEvaluate(expression, out var value, out var error))
        {
            return ExpressionEvaluator.Format(value);
        }

        return $"Error: {error}";
    }
}
