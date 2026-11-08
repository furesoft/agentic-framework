using System;
using System.Globalization;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// One entry of the message queue under the input: a message the user wrote while the model was
/// still answering. The entry can be dropped or moved before it is sent.
/// </summary>
public sealed partial class QueuedMessageItemViewModel : ObservableObject
{
    private readonly ILocalizationService _localization;
    private readonly Action<QueuedMessageItemViewModel> _remove;
    private readonly Action<QueuedMessageItemViewModel, int> _move;

    /// <summary>Initializes a new instance of the <see cref="QueuedMessageItemViewModel"/> class.</summary>
    /// <param name="message">The queued message this chip stands for.</param>
    /// <param name="localization">Localization service for the labels.</param>
    /// <param name="remove">Action that drops this entry from the queue.</param>
    /// <param name="move">Action that moves this entry; the argument is -1 for up and +1 for down.</param>
    public QueuedMessageItemViewModel(
        QueuedChatMessage message,
        ILocalizationService localization,
        Action<QueuedMessageItemViewModel> remove,
        Action<QueuedMessageItemViewModel, int> move)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(remove);
        ArgumentNullException.ThrowIfNull(move);

        _localization = localization;
        _remove = remove;
        _move = move;

        Id = message.Id;
        Text = message.Text;
    }

    /// <summary>Gets the identifier of the queued message.</summary>
    public string Id { get; }

    /// <summary>Gets the text that will be sent.</summary>
    public string Text { get; }

    /// <summary>Gets or sets the one based position shown in front of the text.</summary>
    [ObservableProperty]
    private string _positionLabel = string.Empty;

    /// <summary>Gets or sets a value indicating whether the entry can move towards the front.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveUpCommand))]
    private bool _canMoveUp;

    /// <summary>Gets or sets a value indicating whether the entry can move towards the end.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(MoveDownCommand))]
    private bool _canMoveDown;

    /// <summary>Gets the localized tooltip of the remove button.</summary>
    public string RemoveTooltip => _localization["Chat.Queue.Remove"];

    /// <summary>Gets the localized tooltip of the button that moves the entry up.</summary>
    public string MoveUpTooltip => _localization["Chat.Queue.MoveUp"];

    /// <summary>Gets the localized tooltip of the button that moves the entry down.</summary>
    public string MoveDownTooltip => _localization["Chat.Queue.MoveDown"];

    /// <summary>Refreshes the already built position label.</summary>
    /// <param name="index">The zero based position in the queue.</param>
    public void SetPosition(int index)
    {
        PositionLabel = (index + 1).ToString(CultureInfo.CurrentCulture);
    }

    [RelayCommand]
    private void Remove() => _remove(this);

    [RelayCommand(CanExecute = nameof(CanMoveUp))]
    private void MoveUp() => _move(this, -1);

    [RelayCommand(CanExecute = nameof(CanMoveDown))]
    private void MoveDown() => _move(this, 1);
}
