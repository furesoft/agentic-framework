using System;
using System.Collections.Generic;
using System.Linq;

namespace AvaloniaAgentWorkspace.Core.Services;

/// <summary>
/// The kind of wait a status line describes. A running tool gets a sober, technical wording instead
/// of a joke, because the user is already watching real work happen in the bubble.
/// </summary>
public enum ChatStatusKind
{
    /// <summary>The model has not produced its first fragment yet.</summary>
    Waiting,

    /// <summary>A tool call is running right now.</summary>
    Tool,
}

/// <summary>
/// The decorative status lines shown while an answer is still being prepared, plus the timing window
/// that keeps them from flickering on short answers.
/// </summary>
/// <remarks>
/// Only localization keys live here — the texts themselves are resolved by the caller, so a culture
/// switch between two phrases is picked up on the very next line.
/// </remarks>
public static class ChatStatusPhrases
{
    /// <summary>
    /// How long the app waits before the first status line appears. Short answers finish inside this
    /// window, so a quick reply never shows a status line at all.
    /// </summary>
    public static readonly TimeSpan FirstDelay = TimeSpan.FromMilliseconds(600);

    /// <summary>How long a single status line stays before the next one replaces it.</summary>
    public static readonly TimeSpan PhraseInterval = TimeSpan.FromSeconds(5);

    private static readonly string[] WaitingKeys =
    [
        "Chat.Status.Waiting.1",
        "Chat.Status.Waiting.2",
        "Chat.Status.Waiting.3",
        "Chat.Status.Waiting.4",
        "Chat.Status.Waiting.5",
        "Chat.Status.Waiting.6",
    ];

    private static readonly string[] ToolKeys =
    [
        "Chat.Status.Tool.1",
        "Chat.Status.Tool.2",
        "Chat.Status.Tool.3",
    ];

    /// <summary>Gets the localization keys that belong to one kind of wait.</summary>
    /// <param name="kind">The kind of wait.</param>
    /// <returns>The keys of the phrases, in their canonical order.</returns>
    public static IReadOnlyList<string> KeysFor(ChatStatusKind kind) => kind switch
    {
        ChatStatusKind.Waiting => WaitingKeys,
        ChatStatusKind.Tool => ToolKeys,
        _ => [],
    };

    /// <summary>
    /// Tells whether enough time has passed for a status line to be shown at all. The answer may
    /// already have produced text by then, which is the caller's decision and not part of this window.
    /// </summary>
    /// <param name="elapsedSinceStart">Time since the exchange started.</param>
    /// <returns><see langword="true"/> once the delay has passed.</returns>
    public static bool ShouldShow(TimeSpan elapsedSinceStart) => elapsedSinceStart >= FirstDelay;

    /// <summary>
    /// Returns the delay before the phrase at <paramref name="phraseIndex"/> is shown: the first line
    /// waits for <see cref="FirstDelay"/>, every later one for <see cref="PhraseInterval"/> after the
    /// previous line.
    /// </summary>
    /// <param name="phraseIndex">Zero-based index of the phrase in the rotation.</param>
    /// <returns>The delay to wait for.</returns>
    public static TimeSpan DelayFor(int phraseIndex) =>
        phraseIndex <= 0 ? FirstDelay : PhraseInterval;
}

/// <summary>
/// Picks the status lines of one wait. Within a cycle no phrase repeats before every phrase of the
/// kind had its turn; a new cycle starts with a different line than the last one so the text never
/// looks stuck.
/// </summary>
/// <remarks>
/// The class holds no timer and touches no UI. That keeps the rotation testable with a seeded
/// <see cref="Random"/> and lets the caller decide when to ask for the next line.
/// </remarks>
public sealed class ChatStatusRotator
{
    private readonly Dictionary<ChatStatusKind, Queue<string>> _pending = new();
    private readonly Dictionary<ChatStatusKind, string> _lastServed = new();
    private readonly Random _random;

    /// <summary>Initializes a new instance of the <see cref="ChatStatusRotator"/> class.</summary>
    /// <param name="random">Random source for the cycle order; tests pass a seeded instance.</param>
    public ChatStatusRotator(Random? random = null) => _random = random ?? Random.Shared;

    /// <summary>Gets the key of the status line that follows the previous one.</summary>
    /// <param name="kind">The kind of wait to phrase.</param>
    /// <returns>A localization key, never the same twice within one cycle.</returns>
    /// <exception cref="InvalidOperationException">No phrase is registered for the kind.</exception>
    public string Next(ChatStatusKind kind)
    {
        var keys = ChatStatusPhrases.KeysFor(kind);

        if (keys.Count == 0)
        {
            throw new InvalidOperationException($"No status phrase is registered for '{kind}'.");
        }

        if (!_pending.TryGetValue(kind, out var queue))
        {
            queue = new Queue<string>();
            _pending[kind] = queue;
        }

        if (queue.Count == 0)
        {
            Refill(kind, keys, queue);
        }

        var key = queue.Dequeue();
        _lastServed[kind] = key;

        return key;
    }

    private void Refill(ChatStatusKind kind, IReadOnlyList<string> keys, Queue<string> queue)
    {
        var order = keys.ToList();

        // Fisher-Yates, so the order of a cycle is not predictable either.
        for (var i = order.Count - 1; i > 0; i--)
        {
            var j = _random.Next(i + 1);
            (order[i], order[j]) = (order[j], order[i]);
        }

        if (order.Count > 1 && _lastServed.TryGetValue(kind, out var last) && order[0] == last)
        {
            // The previous cycle ended with this line; starting the next one with it would read as
            // a stuck label instead of a new thought.
            (order[0], order[1]) = (order[1], order[0]);
        }

        foreach (var key in order)
        {
            queue.Enqueue(key);
        }
    }
}
