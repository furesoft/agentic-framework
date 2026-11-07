using System;
using System.Collections.Generic;

namespace AvaloniaAgentWorkspace.Core.Models;

/// <summary>
/// Variable innerhalb eines Prompt-Templates (z. B. <c>{{topic}}</c>).
/// </summary>
public sealed class PromptVariable
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string? DefaultValue { get; set; }

    public bool IsRequired { get; set; }
}

/// <summary>
/// Wiederverwendbares Prompt-Template mit Variablen.
/// </summary>
public sealed class PromptTemplate
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Template { get; set; } = string.Empty;

    public List<PromptVariable> Variables { get; set; } = [];

    public List<string> Tags { get; set; } = [];

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
