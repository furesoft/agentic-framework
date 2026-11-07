using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Kapselt Semantic Kernel und den konfigurierten LLM-Endpunkt (LM Studio).
/// </summary>
public interface ISemanticKernelService
{
    /// <summary>Namen der registrierten Plugins.</summary>
    IReadOnlyList<string> RegisteredPlugins { get; }

    /// <summary>Sendet den Verlauf nicht-streamend und gibt die vollständige Antwort zurück.</summary>
    Task<string> SendAsync(IEnumerable<ChatMessageModel> history, CancellationToken cancellationToken = default);

    /// <summary>Sendet den Verlauf streamend und liefert Textfragmente.</summary>
    IAsyncEnumerable<string> StreamAsync(IEnumerable<ChatMessageModel> history, CancellationToken cancellationToken = default);

    /// <summary>Prüft, ob der konfigurierte Endpunkt erreichbar ist.</summary>
    Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>Registriert ein Semantic-Kernel-Plugin (Objektinstanz mit <c>[KernelFunction]</c>-Methoden).</summary>
    void RegisterPlugin(object plugin, string? pluginName = null);
}
