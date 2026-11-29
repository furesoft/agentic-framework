using System;
using System.Threading;

namespace AvaloniaAgentWorkspace.Core.Services;

public sealed class SubagentRunScope : IDisposable
{
    private readonly AsyncLocal<State?> _state;
    private readonly State _previous;
    private readonly State _stateValue;

    private SubagentRunScope(AsyncLocal<State?> state, State previous, State stateValue)
    {
        _state = state;
        _previous = previous;
        _stateValue = stateValue;
        state.Value = stateValue;
    }

    public static AsyncLocal<State?> StateLocal { get; } = new();

    public static SubagentRunScope Begin(int maximumRuns)
    {
        var previous = StateLocal.Value;
        var next = previous ?? new State(maximumRuns);
        if (previous is null)
            return new SubagentRunScope(StateLocal, previous, next);
        return new SubagentRunScope(StateLocal, previous, previous);
    }

    public static bool TryReserve(int maximumRuns)
    {
        var state = StateLocal.Value ?? new State(maximumRuns);
        StateLocal.Value = state;
        return state.TryReserve(maximumRuns);
    }

    public void Dispose()
    {
        StateLocal.Value = _previous;
    }

    public sealed class State
    {
        private readonly Lock _sync = new();
        private int _runs;

        public State(int maximumRuns) => MaximumRuns = maximumRuns;
        public int MaximumRuns { get; }

        public bool TryReserve(int requestedMaximum)
        {
            lock (_sync)
            {
                if (_runs >= requestedMaximum)
                    return false;
                _runs++;
                return true;
            }
        }
    }
}
