using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AdaptiveCards;
using AvaloniaAgentWorkspace.Core.Cards;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Markdown;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvaloniaAgentWorkspace.App.ViewModels;

/// <summary>
/// A single message bubble inside the chat view. The content stays mutable so
/// streamed fragments can be appended while the answer is generated.
/// </summary>
public sealed partial class ChatMessageItemViewModel : ObservableObject
{
    /// <summary>
    /// Minimum interval between two markdown refreshes while an answer streams. Re-rendering the
    /// whole markdown document per token would dominate the frame time.
    /// </summary>
    private static readonly TimeSpan MarkdownRefreshInterval = TimeSpan.FromMilliseconds(100);

    private readonly ILocalizationService _localization;
    private readonly IClipboardWriter _clipboardWriter;
    private readonly StringBuilder _contentBuilder;
    private readonly StringBuilder _reasoningBuilder;
    private readonly Stopwatch _markdownRefresh = Stopwatch.StartNew();
    private readonly Dictionary<string, SubagentRunItemViewModel> _subagentRunsById = new(StringComparer.Ordinal);
    private readonly List<SubagentRunItemViewModel> _subagentRunOrder = [];

    private TimeSpan? _reasoningDuration;
    private ChatTokenUsage? _usage;
    private decimal? _estimatedCost;
    /// <summary>Initializes a new instance of the <see cref="ChatMessageItemViewModel"/> class.</summary>
    /// <param name="localization">Localization service for the author label.</param>
    /// <param name="clipboardWriter">Clipboard used by the copy commands.</param>
    /// <param name="role">Role of the message.</param>
    /// <param name="content">Initial message text.</param>
    /// <param name="reasoning">Reasoning a restored message carries, if any.</param>
    /// <param name="usage">Token usage a restored answer carries, if any.</param>
    /// <param name="estimatedCost">Estimated cost a restored answer carries, if any.</param>
    /// <param name="images">Images a restored message carries, if any.</param>
    /// <param name="attachedText">Text of the files that were sent with the message, if any.</param>
    /// <param name="attachedFileNames">Names of the files a user message carries, if any.</param>
    /// <param name="subagentRuns">Subagent runs restored with this message, if any.</param>
    public ChatMessageItemViewModel(
        ILocalizationService localization,
        IClipboardWriter clipboardWriter,
        ChatRole role,
        string content = "",
        string? reasoning = null,
        ChatTokenUsage? usage = null,
        decimal? estimatedCost = null,
        IEnumerable<ChatMessageImage>? images = null,
        string? attachedText = null,
        IEnumerable<string>? attachedFileNames = null,
        IEnumerable<SubagentRunRecord>? subagentRuns = null)
    {
        ArgumentNullException.ThrowIfNull(localization);
        ArgumentNullException.ThrowIfNull(clipboardWriter);

        _localization = localization;
        _clipboardWriter = clipboardWriter;
        _contentBuilder = new StringBuilder(content);
        _reasoningBuilder = new StringBuilder(reasoning ?? string.Empty);
        Role = role;
        _content = content;
        _markdownContent = content;
        _reasoning = reasoning ?? string.Empty;
        _isReasoningComplete = _reasoningBuilder.Length > 0;

        ApplyAdaptiveCards();
        SetUsage(usage, estimatedCost);
        AttachedText = attachedText;

        foreach (var image in images ?? [])
        {
            Images.Add(image);
        }

        foreach (var name in attachedFileNames ?? [])
        {
            AttachedFileNames.Add(name);
        }

        foreach (var run in subagentRuns ?? [])
        {
            ApplySubagentRunUpdate(new SubagentRunUpdate(run));
        }
    }

    /// <summary>
    /// Gets the text of the files that were sent with this message. It goes to the model only and
    /// is deliberately not shown in the bubble, where the file chips name the sources instead.
    /// </summary>
    public string? AttachedText { get; }

    /// <summary>Gets the names of the files this message carries.</summary>
    public ObservableCollection<string> AttachedFileNames { get; } = [];

    /// <summary>Gets a value indicating whether the bubble shows a list of file names.</summary>
    public bool HasAttachedFiles => AttachedFileNames.Count > 0;

    /// <summary>
    /// Gets the tokens the provider reported for this answer, or <see langword="null"/> when it
    /// reported none.
    /// </summary>
    public ChatTokenUsage? Usage => _usage;

    /// <summary>Gets the cost estimated for this answer, or <see langword="null"/>.</summary>
    public decimal? EstimatedCost => _estimatedCost;

    /// <summary>Gets the images of this message, for example a screenshot a tool returned.</summary>
    public ObservableCollection<ChatMessageImage> Images { get; } = [];

    /// <summary>
    /// Gets the tool calls this message caused. They are shown above the answer text so the user can
    /// follow what the agent did before it answered.
    /// </summary>
    public ObservableCollection<ToolCallViewModel> ToolCalls { get; } = [];

    /// <summary>Gets a value indicating whether the bubble has to show a tool log.</summary>
    public bool HasToolCalls => ToolCalls.Count > 0;

    /// <summary>Gets the subagent runs started while this message was generated.</summary>
    public ObservableCollection<SubagentRunItemViewModel> SubagentRuns { get; } = [];

    /// <summary>Gets the interleaved tool and top-level subagent activity shown in the message.</summary>
    public ObservableCollection<ChatActivityItemViewModel> Activities { get; } = [];

    /// <summary>Gets whether this message has any tool or subagent activity to display.</summary>
    public bool HasActivities => Activities.Count > 0;

    /// <summary>Gets whether this message has any subagent runs.</summary>
    public bool HasSubagentRuns => _subagentRunOrder.Count > 0;

    /// <summary>Gets the number of subagent runs in this message.</summary>
    public int SubagentRunCount => _subagentRunOrder.Count;

    /// <summary>Gets the sum of the durations reported by the subagent runs.</summary>
    public TimeSpan TotalSubagentDuration
        => _subagentRunOrder.Aggregate(
            TimeSpan.Zero,
            static (duration, run) => duration + run.Run.Duration);

    /// <summary>Gets the known token total reported by the subagent runs.</summary>
    public long? TotalSubagentTokens
        => _subagentRunOrder.Any(static run => run.Run.TokenUsage is not null)
            ? _subagentRunOrder.Sum(static run => run.Run.TokenUsage is { } usage
                ? (long)usage.PromptTokens + usage.CompletionTokens
                : 0)
            : null;

    /// <summary>Gets the localized summary of all subagent runs.</summary>
    public string SubagentSummary => SubagentRunFormatter.FormatSummary(
        SubagentRunCount,
        TotalSubagentDuration,
        TotalSubagentTokens,
        _localization);

    /// <summary>Gets the localized tooltip for the subagent list expander.</summary>
    public string SubagentListTooltip
        => IsSubagentListExpanded
            ? _localization["Chat.Subagent.Collapse"]
            : _localization["Chat.Subagent.Expand"];

    /// <summary>Gets or sets whether the subagent activity list is expanded.</summary>
    [ObservableProperty]
    private bool _isSubagentListExpanded;

    /// <summary>
    /// Applies one event of a tool call: the first event opens an entry, a later event fills in the
    /// result of the still running entry of the same function.
    /// </summary>
    /// <param name="activity">The event reported by the kernel.</param>
    public void ApplyToolActivity(ToolActivity activity)
    {
        ArgumentNullException.ThrowIfNull(activity);

        var running = FindRunning(activity.FunctionName);

        if (running is null)
        {
            var call = new ToolCallViewModel(_localization, activity);
            ToolCalls.Add(call);
            Activities.Add(new ChatActivityItemViewModel(call));
            OnPropertyChanged(nameof(HasToolCalls));
            OnPropertyChanged(nameof(HasActivities));
            return;
        }

        running.Apply(activity);
    }

    /// <summary>Adds a call restored from a stored message.</summary>
    /// <param name="record">The stored call.</param>
    public void RestoreToolCall(ToolCallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        var call = new ToolCallViewModel(_localization, record);
        ToolCalls.Add(call);
        Activities.Add(new ChatActivityItemViewModel(call));
        OnPropertyChanged(nameof(HasToolCalls));
        OnPropertyChanged(nameof(HasActivities));
    }

    /// <summary>Applies an update to its existing run, or appends the first update in arrival order.</summary>
    /// <param name="update">The complete current state of a subagent run.</param>
    public void ApplySubagentRunUpdate(SubagentRunUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        ArgumentNullException.ThrowIfNull(update.Run);

        if (_subagentRunsById.TryGetValue(update.Run.Id, out var existing))
        {
            existing.Update(update.Run);
        }
        else
        {
            var created = new SubagentRunItemViewModel(_localization, update.Run);
            _subagentRunsById.Add(update.Run.Id, created);
            _subagentRunOrder.Add(created);
            AttachSubagentRun(created);
            AttachWaitingSubagentChildren(created);
        }

        UpdateSubagentActivityVisibility();
        OnPropertyChanged(nameof(HasSubagentRuns));
        OnPropertyChanged(nameof(SubagentRunCount));
        OnPropertyChanged(nameof(TotalSubagentDuration));
        OnPropertyChanged(nameof(TotalSubagentTokens));
        OnPropertyChanged(nameof(SubagentSummary));
        OnPropertyChanged(nameof(IsToolRunning));
    }

    [RelayCommand]
    private void ToggleSubagentList() => IsSubagentListExpanded = !IsSubagentListExpanded;

    private void AttachSubagentRun(SubagentRunItemViewModel run)
    {
        var parentId = run.Run.ParentId;
        if (parentId is not null
            && !string.Equals(parentId, run.Run.Id, StringComparison.Ordinal)
            && _subagentRunsById.TryGetValue(parentId, out var parent)
            && run.Run.Depth > parent.Run.Depth)
        {
            parent.AddChild(run);
            return;
        }

        if (!SubagentRuns.Contains(run))
        {
            SubagentRuns.Add(run);
            Activities.Add(new ChatActivityItemViewModel(run, IsSubagentListExpanded));
            OnPropertyChanged(nameof(HasActivities));
        }
    }

    private void AttachWaitingSubagentChildren(SubagentRunItemViewModel parent)
    {
        foreach (var child in _subagentRunOrder)
        {
            if (ReferenceEquals(child, parent)
                || !string.Equals(child.Run.ParentId, parent.Run.Id, StringComparison.Ordinal)
                || child.Run.Depth <= parent.Run.Depth
                || parent.Children.Contains(child))
            {
                continue;
            }

            SubagentRuns.Remove(child);
            RemoveSubagentActivity(child);
            parent.AddChild(child);
        }
    }

    private void RemoveSubagentActivity(SubagentRunItemViewModel run)
    {
        for (var index = 0; index < Activities.Count; index++)
        {
            if (ReferenceEquals(Activities[index].SubagentRun, run))
            {
                Activities.RemoveAt(index);
                OnPropertyChanged(nameof(HasActivities));
                return;
            }
        }
    }

    private void UpdateSubagentActivityVisibility()
    {
        foreach (var activity in Activities)
        {
            if (activity.SubagentRun is not null)
            {
                activity.IsVisible = IsSubagentListExpanded;
            }
        }
    }

    private ToolCallViewModel? FindRunning(string functionName)
    {
        for (var index = ToolCalls.Count - 1; index >= 0; index--)
        {
            var candidate = ToolCalls[index];

            if (!candidate.IsComplete && string.Equals(candidate.FunctionName, functionName, StringComparison.Ordinal))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Gets a value indicating whether the bubble has to show image content.</summary>
    public bool HasImages => Images.Count > 0;

    /// <summary>Adds an image to the bubble and raises the visibility notification.</summary>
    /// <param name="attachment">The stored attachment.</param>
    /// <param name="fullPath">The absolute path of the stored file.</param>
    public void AddImage(ChatAttachment attachment, string fullPath)
    {
        ArgumentNullException.ThrowIfNull(attachment);
        ArgumentException.ThrowIfNullOrWhiteSpace(fullPath);

        Images.Add(new ChatMessageImage(attachment, fullPath));
        OnPropertyChanged(nameof(HasImages));
    }

    /// <summary>Gets the role of the message.</summary>
    public ChatRole Role { get; }

    /// <summary>Gets or sets the message text.</summary>
    [ObservableProperty]
    private string _content = string.Empty;

    /// <summary>Gets or sets the message text without the adaptive card payloads it contains.</summary>
    [ObservableProperty]
    private string _markdownContent = string.Empty;

    /// <summary>Gets or sets a value indicating whether the message carries adaptive cards.</summary>
    [ObservableProperty]
    private bool _hasCards;
    /// <summary>Gets or sets the localized error shown when copying to the clipboard failed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCopyError))]
    private string? _copyError;

    /// <summary>Gets a value indicating whether the last copy attempt failed.</summary>
    public bool HasCopyError => !string.IsNullOrEmpty(CopyError);

    /// <summary>
    /// Gets or sets the reasoning the model produced before the answer. It is displayed in its own
    /// collapsible block and never becomes part of <see cref="Content"/>.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReasoning))]
    [NotifyPropertyChangedFor(nameof(ReasoningHeader))]
    private string _reasoning = string.Empty;

    /// <summary>Gets or sets a value indicating whether the model finished thinking.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReasoningHeader))]
    private bool _isReasoningComplete;

    /// <summary>Gets or sets a value indicating whether the reasoning block is unfolded.</summary>
    [ObservableProperty]
    private bool _isReasoningExpanded;

    /// <summary>
    /// Gets or sets a value indicating whether the answer is still arriving. Drives the typing
    /// animation inside the bubble; restored messages are never streaming.
    /// </summary>
    [ObservableProperty]
    private bool _isStreaming;

    /// <summary>
    /// Gets or sets the decorative status line shown next to the typing dots, for example
    /// "Untangling spaghetti …". <see langword="null"/> hides the line; the texts are purely
    /// cosmetic and never influence the exchange.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusText))]
    private string? _statusText;

    /// <summary>Gets a value indicating whether the bubble shows a status line.</summary>
    public bool HasStatusText => !string.IsNullOrEmpty(StatusText);

    /// <summary>
    /// Gets a value indicating whether one of the tool calls of this message is still running. The
    /// status line switches to a sober wording while that is the case.
    /// </summary>
    public bool IsToolRunning
    {
        get
        {
            foreach (var run in _subagentRunOrder)
            {
                if (run.IsRunning)
                {
                    return true;
                }
            }

            foreach (var call in ToolCalls)
            {
                if (!call.IsComplete)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Gets or sets the footer line of the bubble: the reported token count and, when the model has
    /// a reference price, the cost estimated from it. <see langword="null"/> hides the line.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUsageText))]
    private string? _usageText;

    /// <summary>Gets a value indicating whether the bubble shows a token or cost footer.</summary>
    public bool HasUsageText => !string.IsNullOrEmpty(UsageText);

    /// <summary>Gets the localized tooltip that marks the shown cost as an estimate.</summary>
    public string UsageTooltip => _localization["Chat.Cost.Tooltip"];

    /// <summary>
    /// Records the reported usage of the answer and refreshes the footer line.
    /// </summary>
    /// <param name="usage">Reported usage, or <see langword="null"/> when the provider sent none.</param>
    /// <param name="estimatedCost">Estimated cost, or <see langword="null"/> when unknown.</param>
    public void SetUsage(ChatTokenUsage? usage, decimal? estimatedCost)
    {
        _usage = usage;
        _estimatedCost = usage is null ? null : estimatedCost;

        if (usage is null)
        {
            UsageText = null;
            return;
        }

        var tokens = ChatTokenUsage.FormatCount(usage.TotalTokens);

        UsageText = _estimatedCost is { } cost
            ? _localization.Get("Chat.Cost.TokensWithEstimate", tokens, FormatCost(cost))
            : _localization.Get("Chat.Cost.TokensOnly", tokens);
    }

    /// <summary>Formats a cost with enough decimals to keep a sub-cent amount readable.</summary>
    /// <param name="cost">Cost in the currency of the reference price.</param>
    /// <returns>The formatted amount.</returns>
    public static string FormatCost(decimal cost)
    {
        var format = Math.Abs(cost) < 0.01m ? "0.0000" : "0.00";

        return "$" + cost.ToString(format, System.Globalization.CultureInfo.CurrentCulture);
    }

    /// <summary>Gets a value indicating whether the message has reasoning to show at all.</summary>
    public bool HasReasoning => !string.IsNullOrEmpty(Reasoning);

    /// <summary>Gets the localized header of the reasoning block.</summary>
    public string ReasoningHeader
    {
        get
        {
            if (!IsReasoningComplete)
            {
                return _localization["Chat.ReasoningInProgress"];
            }

            return _reasoningDuration is { } duration
                ? _localization.Get("Chat.ReasoningFinished", Math.Ceiling(duration.TotalSeconds))
                : _localization["Chat.ReasoningFinishedUnknown"];
        }
    }
    /// <summary>
    /// Gets the adaptive cards embedded in the message, in document order, including the JSON each
    /// card was read from. A card is a fenced <c>AdaptiveCard</c> JSON block inside the answer; the
    /// block itself never reaches the markdown view.
    /// </summary>
    public ObservableCollection<AdaptiveCardItemViewModel> Cards { get; } = [];

    /// <summary>
    /// Splits the message text into markdown and adaptive cards. Called once after the answer is
    /// complete — running it per streamed fragment would re-parse the whole text on every token.
    /// </summary>
    public void ApplyAdaptiveCards()
    {
        if (!IsAssistant)
        {
            MarkdownContent = Content;
            return;
        }

        var document = AdaptiveCardParser.Extract(Content);

        MarkdownContent = document.Markdown;
        Cards.Clear();

        foreach (var card in document.Cards)
        {
            Cards.Add(new AdaptiveCardItemViewModel(card, _localization, _clipboardWriter));
        }

        HasCards = Cards.Count > 0;
    }

    /// <summary>
    /// Appends a streamed answer fragment. The plain text follows every fragment, the markdown
    /// rendering only every <see cref="MarkdownRefreshInterval"/>.
    /// </summary>
    /// <param name="fragment">The fragment as it arrived from the model.</param>
    public void AppendContent(string? fragment)
    {
        if (string.IsNullOrEmpty(fragment))
        {
            return;
        }

        _contentBuilder.Append(fragment);
        Content = _contentBuilder.ToString();

        if (!IsAssistant)
        {
            MarkdownContent = Content;
            return;
        }

        if (_markdownRefresh.Elapsed < MarkdownRefreshInterval)
        {
            return;
        }

        MarkdownContent = Content;
        _markdownRefresh.Restart();
    }

    /// <summary>Publishes the accumulated text as markdown once the stream ended.</summary>
    public void CommitStreamingContent()
    {
        Content = _contentBuilder.ToString();
        MarkdownContent = Content;
        _markdownRefresh.Restart();
    }

    /// <summary>Appends a streamed reasoning fragment and unfolds the block while thinking.</summary>
    /// <param name="fragment">The reasoning fragment as it arrived from the model.</param>
    public void AppendReasoning(string? fragment)
    {
        if (string.IsNullOrEmpty(fragment))
        {
            return;
        }

        _reasoningBuilder.Append(fragment);
        Reasoning = _reasoningBuilder.ToString();
        IsReasoningExpanded = true;
    }

    /// <summary>Marks the reasoning as finished and folds the block away again.</summary>
    /// <param name="duration">How long the model was thinking.</param>
    public void CompleteReasoning(TimeSpan duration)
    {
        if (_reasoningBuilder.Length == 0)
        {
            return;
        }

        _reasoningDuration = duration;
        IsReasoningComplete = true;
        IsReasoningExpanded = false;
    }

    /// <summary>Unfolds or folds the reasoning block.</summary>
    [RelayCommand]
    private void ToggleReasoning() => IsReasoningExpanded = !IsReasoningExpanded;

    /// <summary>Gets a value indicating whether the message was written by the user.</summary>
    public bool IsUser => Role == ChatRole.User;

    /// <summary>Gets a value indicating whether the message is rendered as markdown.</summary>
    public bool IsAssistant => Role == ChatRole.Assistant;

    /// <summary>
    /// Gets a value indicating whether the message is rendered as plain text. Tool and system
    /// messages fall into this group because they are never streamed as markdown.
    /// </summary>
    public bool IsPlainText => !IsAssistant;

    /// <summary>Gets the localized author label.</summary>
    public string Author => Role switch
    {
        ChatRole.User => _localization["Chat.RoleUser"],
        ChatRole.Assistant => _localization["Chat.RoleAssistant"],
        ChatRole.Tool => _localization["Chat.RoleTool"],
        _ => _localization["Chat.RoleSystem"],
    };

    /// <summary>
    /// Gets the text the reader sees: markdown formatting characters, code fences and adaptive
    /// card payloads are stripped. Answers are reduced from markdown, user messages are plain text.
    /// </summary>
    public string PlainText => IsAssistant
        ? MarkdownPlainTextConverter.ToPlainText(MarkdownContent)
        : Content;

    /// <summary>
    /// Gets the copyable source: the raw markdown of an answer including its code blocks, or the
    /// plain text of a user message. Adaptive card JSON is never part of it.
    /// </summary>
    public string CopyableMarkdown => IsAssistant ? MarkdownContent : Content;

    /// <summary>Gets the localized tooltip of the text copy button.</summary>
    public string CopyTextTooltip => _localization["Chat.CopyText"];

    /// <summary>Gets the localized tooltip of the markdown copy button.</summary>
    public string CopyMarkdownTooltip => _localization["Chat.CopyMarkdown"];

    /// <summary>
    /// Gets or sets the handler that reads this message out loud. The chat page installs it, so the
    /// bubble itself never depends on the speech engine and stays testable.
    /// </summary>
    public Func<ChatMessageItemViewModel, Task>? SpeechHandler { get; set; }

    /// <summary>Gets or sets a value indicating whether the speaker button is shown.</summary>
    [ObservableProperty]
    private bool _canSpeak;

    /// <summary>Gets or sets a value indicating whether this message is being read right now.</summary>
    [ObservableProperty]
    private bool _isSpeaking;

    /// <summary>Gets the localized tooltip of the speaker button.</summary>
    public string SpeechTooltip => _localization[IsSpeaking ? "Chat.Speech.Stop" : "Chat.Speech.Play"];

    partial void OnIsSpeakingChanged(bool value) => OnPropertyChanged(nameof(SpeechTooltip));

    /// <summary>Starts or stops reading this message out loud.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private Task ToggleSpeechAsync() => SpeechHandler?.Invoke(this) ?? Task.CompletedTask;

    /// <summary>Creates the kernel model of this message.</summary>
    /// <returns>A new <see cref="ChatMessageModel"/> instance.</returns>
    public ChatMessageModel ToModel() => new()
    {
        Role = Role,
        Content = Content,
        Reasoning = string.IsNullOrEmpty(Reasoning) ? null : Reasoning,
        PromptTokens = _usage?.PromptTokens,
        CompletionTokens = _usage?.CompletionTokens,
        EstimatedCost = _estimatedCost,
        Attachments = Images.Count == 0 ? null : Images.Select(static image => image.Attachment).ToList(),
        AttachedText = AttachedText,
        SubagentRuns = _subagentRunOrder.Count == 0
            ? null
            : _subagentRunOrder.Select(static run => run.Run).ToList(),
        ToolCalls = ToolCalls.Count == 0
            ? []
            : ToolCalls
                .Select(static call => new ToolCallRecord(call.FunctionName, call.Arguments, call.Result))
                .ToList(),
    };

    /// <summary>Copies the visible text of the message to the clipboard.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private Task CopyTextAsync(CancellationToken cancellationToken)
        => CopyAsync(PlainText, cancellationToken);

    /// <summary>Copies the markdown source of the message to the clipboard.</summary>
    /// <returns>A task representing the asynchronous operation.</returns>
    [RelayCommand]
    private Task CopyMarkdownAsync(CancellationToken cancellationToken)
        => CopyAsync(CopyableMarkdown, cancellationToken);

    /// <summary>Raises change notifications for all localized text after a culture change.</summary>
    public void RefreshLocalizedText()
    {
        OnPropertyChanged(nameof(Author));
        OnPropertyChanged(nameof(CopyTextTooltip));
        OnPropertyChanged(nameof(CopyMarkdownTooltip));
        OnPropertyChanged(nameof(SpeechTooltip));
        OnPropertyChanged(nameof(ReasoningHeader));
        OnPropertyChanged(nameof(UsageTooltip));
        OnPropertyChanged(nameof(SubagentSummary));
        OnPropertyChanged(nameof(SubagentListTooltip));
        // Re-rendering keeps the culture-specific number formatting of the new culture.
        SetUsage(_usage, _estimatedCost);

        foreach (var call in ToolCalls)
        {
            call.RefreshLocalizedText();
        }

        foreach (var run in SubagentRuns)
        {
            run.RefreshLocalizedText();
        }

        foreach (var card in Cards)
        {
            card.RefreshLocalizedText();
        }

        // The previous message names the old culture only, so it is dropped rather than translated.
        CopyError = null;
    }

    partial void OnIsSubagentListExpandedChanged(bool value)
    {
        OnPropertyChanged(nameof(SubagentListTooltip));
        UpdateSubagentActivityVisibility();
    }

    private async Task CopyAsync(string text, CancellationToken cancellationToken)
    {
        try
        {
            await _clipboardWriter.SetTextAsync(text, cancellationToken).ConfigureAwait(true);
            CopyError = null;
        }
        catch (OperationCanceledException)
        {
            // The user cancelled; nothing was copied and nothing needs reporting.
        }
        catch (Exception exception)
        {
            CopyError = _localization.Get("Chat.CopyFailed", exception.Message);
        }
    }
}
