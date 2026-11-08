using System;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// View model of the tool approval dialog: shows what the agent wants to run and offers the three
/// answers the filter understands.
/// </summary>
/// <remarks>
/// The dialog only reports the choice; granting and logging stay with
/// <c>ToolApprovalFunctionFilter</c>, so a cancelled dialog can never approve a call.
/// </remarks>
public sealed partial class ToolApprovalDialogViewModel : ObservableObject
{
    /// <summary>Initializes a new instance of the <see cref="ToolApprovalDialogViewModel"/> class.</summary>
    /// <param name="request">The pending call.</param>
    /// <param name="localization">Localization service for the host's own texts.</param>
    public ToolApprovalDialogViewModel(ToolApprovalRequest request, ILocalizationService localization)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(localization);

        FunctionName = request.FunctionName;
        Arguments = request.Arguments;

        Title = localization["ToolApproval.Dialog.Title"];
        Description = localization["ToolApproval.Dialog.Description"];
        FunctionLabel = localization["ToolApproval.Dialog.Function"];
        ArgumentsLabel = localization["ToolApproval.Dialog.Arguments"];
        NoArgumentsText = localization["ToolApproval.Dialog.NoArguments"];
        AllowOnceLabel = localization["ToolApproval.Dialog.AllowOnce"];
        AllowForSessionLabel = localization["ToolApproval.Dialog.AllowForSession"];
        AllowAlwaysLabel = localization["ToolApproval.Dialog.AllowAlways"];
        AllowAlwaysHint = localization["ToolApproval.Dialog.AllowAlwaysHint"];
        DenyLabel = localization["ToolApproval.Dialog.Deny"];
    }

    /// <summary>Raised when the dialog has to close, carrying the user's decision.</summary>
    public event EventHandler<ToolApprovalChoice>? RequestClose;

    /// <summary>Gets the localized dialog heading.</summary>
    public string Title { get; }

    /// <summary>Gets the localized explanation above the call.</summary>
    public string Description { get; }

    /// <summary>Gets the localized label in front of the function name.</summary>
    public string FunctionLabel { get; }

    /// <summary>Gets the localized label in front of the arguments.</summary>
    public string ArgumentsLabel { get; }

    /// <summary>Gets the localized placeholder shown when the call has no arguments.</summary>
    public string NoArgumentsText { get; }

    /// <summary>Gets the localized label of the "allow once" button.</summary>
    public string AllowOnceLabel { get; }

    /// <summary>Gets the localized label of the "allow for this session" button.</summary>
    public string AllowForSessionLabel { get; }

    /// <summary>Gets the localized label of the "always allow" button.</summary>
    public string AllowAlwaysLabel { get; }

    /// <summary>Gets the localized explanation shown next to the "always allow" button.</summary>
    public string AllowAlwaysHint { get; }

    /// <summary>Gets the localized label of the deny button.</summary>
    public string DenyLabel { get; }

    /// <summary>Gets the name of the function the model wants to run.</summary>
    public string FunctionName { get; }

    /// <summary>Gets the arguments of the call, already rendered as text.</summary>
    public string Arguments { get; }

    /// <summary>Gets a value indicating whether the call carries arguments.</summary>
    public bool HasArguments => !string.IsNullOrWhiteSpace(Arguments);

    /// <summary>Runs the call this one time.</summary>
    [RelayCommand]
    private void AllowOnce() => RequestClose?.Invoke(this, ToolApprovalChoice.AllowOnce);

    /// <summary>Runs the call and every further call of the same function in this session.</summary>
    [RelayCommand]
    private void AllowForSession() => RequestClose?.Invoke(this, ToolApprovalChoice.AllowForSession);

    /// <summary>
    /// Runs the call and allows the function from now on in every session and at every level.
    /// </summary>
    [RelayCommand]
    private void AllowAlways() => RequestClose?.Invoke(this, ToolApprovalChoice.AllowAlways);

    /// <summary>Refuses the call.</summary>
    [RelayCommand]
    private void Deny() => RequestClose?.Invoke(this, ToolApprovalChoice.Deny);
}
