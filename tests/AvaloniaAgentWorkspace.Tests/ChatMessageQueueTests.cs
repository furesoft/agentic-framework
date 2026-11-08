using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Checks the rules of the message queue: a message composed while the model is answering waits in
/// the conversation, is sent in order and can still be dropped or moved.
/// </summary>
public sealed class ChatMessageQueueTests
{
    [Fact]
    public void Enqueue_AppendsInOrder()
    {
        var queue = new List<QueuedChatMessage>();

        ChatMessageQueue.Enqueue(queue, "erste");
        ChatMessageQueue.Enqueue(queue, "zweite");

        Assert.Equal(2, queue.Count);
        Assert.Equal("erste", queue[0].Text);
        Assert.Equal("zweite", queue[1].Text);
    }

    [Fact]
    public void Enqueue_TrimsAndIgnoresBlankText()
    {
        var queue = new List<QueuedChatMessage>();

        Assert.Null(ChatMessageQueue.Enqueue(queue, "   "));
        Assert.Null(ChatMessageQueue.Enqueue(queue, string.Empty));

        var entry = ChatMessageQueue.Enqueue(queue, "  Text  ");

        Assert.NotNull(entry);
        Assert.Equal("Text", entry!.Text);
        Assert.Single(queue);
    }

    [Fact]
    public void Dequeue_TakesTheFirstEntryAndKeepsTheRest()
    {
        var queue = new List<QueuedChatMessage>();
        ChatMessageQueue.Enqueue(queue, "erste");
        ChatMessageQueue.Enqueue(queue, "zweite");

        var first = ChatMessageQueue.Dequeue(queue);

        Assert.Equal("erste", first?.Text);
        Assert.Single(queue);
        Assert.Equal("zweite", queue[0].Text);
    }

    [Fact]
    public void Dequeue_ReturnsNullOnAnEmptyQueue()
        => Assert.Null(ChatMessageQueue.Dequeue(new List<QueuedChatMessage>()));

    [Fact]
    public void Remove_DropsOnlyTheMatchingEntry()
    {
        var queue = new List<QueuedChatMessage>();
        ChatMessageQueue.Enqueue(queue, "erste");
        var second = ChatMessageQueue.Enqueue(queue, "zweite")!;
        ChatMessageQueue.Enqueue(queue, "dritte");

        Assert.True(ChatMessageQueue.Remove(queue, second.Id));
        Assert.Equal(new[] { "erste", "dritte" }, queue.Select(item => item.Text));
        Assert.False(ChatMessageQueue.Remove(queue, second.Id));
    }

    [Fact]
    public void Move_ReordersTheQueue()
    {
        var queue = new List<QueuedChatMessage>();
        var first = ChatMessageQueue.Enqueue(queue, "erste")!;
        var second = ChatMessageQueue.Enqueue(queue, "zweite")!;
        var third = ChatMessageQueue.Enqueue(queue, "dritte")!;

        Assert.True(ChatMessageQueue.Move(queue, third.Id, -1));
        Assert.Equal(new[] { "erste", "dritte", "zweite" }, queue.Select(item => item.Text));

        Assert.True(ChatMessageQueue.Move(queue, first.Id, 1));
        Assert.Equal(new[] { "dritte", "erste", "zweite" }, queue.Select(item => item.Text));
    }

    [Fact]
    public void Move_KeepsTheEndsInPlace()
    {
        var queue = new List<QueuedChatMessage>();
        var first = ChatMessageQueue.Enqueue(queue, "erste")!;
        var second = ChatMessageQueue.Enqueue(queue, "zweite")!;

        Assert.False(ChatMessageQueue.Move(queue, first.Id, -1));
        Assert.False(ChatMessageQueue.Move(queue, second.Id, 1));
        Assert.Equal(new[] { "erste", "zweite" }, queue.Select(item => item.Text));
    }

    [Fact]
    public void Move_ReportsAMissingEntry()
        => Assert.False(ChatMessageQueue.Move([], "unbekannt", 1));

    [Fact]
    public void Session_StartsWithAnEmptyQueueAndRepairsANullList()
    {
        Assert.Empty(new ChatSession().PendingMessages);
        Assert.Empty(new ChatSession { PendingMessages = null! }.PendingMessages);
    }

    [Fact]
    public void Session_RoundTripKeepsTheQueue()
    {
        var session = ChatSession.CreateEmpty();
        ChatMessageQueue.Enqueue(session.PendingMessages, "erste");
        ChatMessageQueue.Enqueue(session.PendingMessages, "zweite");

        var document = new ChatSessionDocument { ActiveSessionId = session.Id, Sessions = [session] };
        var restored = ChatSessionSerializer.Deserialize(ChatSessionSerializer.Serialize(document));
        var queue = restored.Sessions.Single().PendingMessages;

        Assert.Equal(new[] { "erste", "zweite" }, queue.Select(item => item.Text));
    }
}
