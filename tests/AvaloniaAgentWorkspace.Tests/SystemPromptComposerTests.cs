using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the composition of the system messages: the user's global instructions must reach every
/// agent, the agent prompt must not be lost, and blank texts must not produce empty messages.
/// </summary>
public class SystemPromptComposerTests
{
    [Fact]
    public void Compose_PutsGlobalInstructionsBeforeTheAgentPrompt()
    {
        var messages = SystemPromptComposer.Compose("Antworte auf Deutsch.", "Du bist ein Assistent.");

        Assert.Equal(2, messages.Count);
        Assert.Equal("Antworte auf Deutsch.", messages[0]);
        Assert.Equal("Du bist ein Assistent.", messages[1]);
    }

    [Fact]
    public void Compose_SkipsBlankInputs()
    {
        Assert.Empty(SystemPromptComposer.Compose(null, null));
        Assert.Empty(SystemPromptComposer.Compose("   ", string.Empty));
        Assert.Empty(SystemPromptComposer.Compose(string.Empty, "\n\t "));
    }

    [Fact]
    public void Compose_KeepsOnlyTheGlobalInstructionsWhenTheCallerBringsItsOwnSystemMessage()
    {
        var messages = SystemPromptComposer.Compose("Antworte auf Deutsch.", "Agent-Prompt", hasExplicitSystemMessage: true);

        var only = Assert.Single(messages);
        Assert.Equal("Antworte auf Deutsch.", only);
    }

    [Fact]
    public void Compose_TrimsSurroundingWhitespace()
    {
        var messages = SystemPromptComposer.Compose("  Deutsch bitte.\n", "\n Du bist ein Assistent.  ");

        Assert.Equal(["Deutsch bitte.", "Du bist ein Assistent."], messages);
    }

    [Fact]
    public void ComposeSingle_JoinsTheMessagesWithABlankLine()
    {
        var text = SystemPromptComposer.ComposeSingle("Deutsch bitte.", "Du bist ein Assistent.");

        Assert.Equal("Deutsch bitte.\n\nDu bist ein Assistent.", text);
    }

    [Fact]
    public void ComposeSingle_ReturnsEmptyStringWhenNothingApplies()
    {
        Assert.Equal(string.Empty, SystemPromptComposer.ComposeSingle(null, "  "));
    }

    [Fact]
    public void Compose_ReturnsAReadOnlyListWithStableOrder()
    {
        var messages = SystemPromptComposer.Compose("Eins", "Zwei");

        Assert.Equal("Eins", messages.First());
        Assert.Equal("Zwei", messages.Last());
    }
}
