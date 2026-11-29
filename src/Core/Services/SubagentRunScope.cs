using System;
using System.Threading;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class SubagentRunScope : IDisposable
{
    private readonly AsyncLocal<State?> _state;
    private readonly State? _previous;

    private SubagentRunScope(AsyncLocal<State?> state, State? previous, State current)
    {
        _state = state;
        _previous = previous;
        state.Value = current;
    }

    public static AsyncLocal<State?> StateLocal { get; } = new();

    private static readonly IProgress<SubagentRunUpdate> ScopeProgress = new ScopeProgressReporter();

    public static string? CurrentRunId => StateLocal.Value?.RunId;
    public static int CurrentDepth => StateLocal.Value?.Depth ?? 0;
    public static IProgress<SubagentRunUpdate> Progress => ScopeProgress;

    public static SubagentRunScope Begin(
        int maximumRuns,
        Action<SubagentRunUpdate>? observer = null)
    {
        var previous = StateLocal.Value;
        var current = previous is null
            ? new State(new Budget(maximumRuns), observer, null, 0)
            : new State(previous.Budget, observer ?? previous.Observer, previous.RunId, previous.Depth);
        return new SubagentRunScope(StateLocal, previous, current);
    }

    public static SubagentRunScope BeginRun(string runId, int depth)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);

        var previous = StateLocal.Value;
        var current = previous is null
            ? new State(new Budget(int.MaxValue), null, runId, depth)
            : new State(previous.Budget, previous.Observer, runId, depth);
        return new SubagentRunScope(StateLocal, previous, current);
    }

    public static bool TryReserve(int maximumRuns)
    {
        return StateLocal.Value?.TryReserve(maximumRuns) ?? true;
    }

    private static void Report(SubagentRunUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        StateLocal.Value?.Observer?.Invoke(update);
    }

    public void Dispose()
    {
        _state.Value = _previous;
    }

    public sealed class State
    {
        internal State(Budget budget, Action<SubagentRunUpdate>? observer, string? runId, int depth)
        {
            Budget = budget;
            Observer = observer;
            RunId = runId;
            Depth = depth;
        }

        internal Budget Budget { get; }
        internal Action<SubagentRunUpdate>? Observer { get; }
        public string? RunId { get; }
        public int Depth { get; }

        public bool TryReserve(int maximumRuns)
            => Budget.TryReserve(maximumRuns);
    }

    internal sealed class Budget
    {
        private readonly Lock _sync = new();
        private readonly int _maximumRuns;
        private int _runs;

        public Budget(int maximumRuns) => _maximumRuns = maximumRuns;

        public bool TryReserve(int maximumRuns)
        {
            lock (_sync)
            {
                if (_runs >= Math.Min(_maximumRuns, maximumRuns))
                    return false;
                _runs++;
                return true;
            }
        }
    }

    private sealed class ScopeProgressReporter : IProgress<SubagentRunUpdate>
    {
        public void Report(SubagentRunUpdate value) => SubagentRunScope.Report(value);
    }
}
