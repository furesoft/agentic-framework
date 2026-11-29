using System;
using System.Collections.Generic;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Models;

namespace AvaloniaAgentWorkspace.Core.Settings;

/// <summary>
/// User-specific settings (persisted in <c>appsettings.user.json</c>).
/// </summary>
public sealed class AppSettings
{
    /// <summary>Language code (<c>de</c>/<c>en</c>); empty means use the system language.</summary>
    public string Language { get; set; } = string.Empty;

    /// <summary><c>System</c>, <c>Light</c> or <c>Dark</c>.</summary>
    public string Theme { get; set; } = "System";

    /// <summary>
    /// Accent color in <c>#AARRGGBB</c> notation; <see langword="null"/> means the system accent color.
    /// </summary>
    public string? AccentColor { get; set; }

    /// <summary>Configured model providers. Never empty once <see cref="EnsureProviderProfiles"/> ran.</summary>
    public List<ModelProviderProfile> ProviderProfiles { get; set; } = [];

    /// <summary>Id of the profile every request uses unless an agent pins its own.</summary>
    public string? ActiveProviderId { get; set; }

    /// <summary>
    /// Legacy endpoint of the days before provider profiles. Only read while a settings file from
    /// that time is migrated; <see cref="EnsureProviderProfiles"/> moves the value into a profile
    /// and clears it, so it is never written back.
    /// </summary>
    public string? LlmEndpoint { get; set; }

    /// <summary>Legacy model name, migrated into the profile like <see cref="LlmEndpoint"/>.</summary>
    public string? LlmModel { get; set; }

    /// <summary>Legacy API key (stored in plain text back then), migrated into the profile.</summary>
    public string? LlmApiKey { get; set; }

    public double Temperature { get; set; } = 0.7;

    /// <summary>
    /// Free-form instructions the user wants every agent to follow, for example the answer language,
    /// the tone or a permanent piece of context.
    /// </summary>
    /// <remarks>
    /// The text is prepended as a system message to every request, in front of the agent's own
    /// system prompt. An empty value means "no additional instructions" and leaves the previous
    /// behaviour untouched.
    /// </remarks>
    public string GlobalSystemPrompt { get; set; } = string.Empty;

    /// <summary>
    /// Whether the text in a sent picture is always recognized and handed to the model, even when
    /// the answering model reads images itself.
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/>: a vision model gets the picture alone, which is
    /// better for layout questions. Turning it on adds the recognized characters next to the
    /// picture, which helps with small print, invoices and screenshots of code. A model without
    /// vision ignores this flag and always falls back to the recognized text.
    /// </remarks>
    public bool OcrImagesAlways { get; set; }

    /// <summary>Identifier of the voice used for reading answers out loud; empty means the default voice.</summary>
    public string? SpeechVoiceId { get; set; }

    /// <summary>Speaking rate relative to normal speed, between 0.5 and 2.0.</summary>
    public double SpeechRate { get; set; } = 1.0;

    /// <summary>Playback volume for spoken answers, between 0 and 1.</summary>
    public double SpeechVolume { get; set; } = 1.0;

    /// <summary>
    /// Whether every finished answer is read out loud without pressing the speaker button.
    /// </summary>
    /// <remarks>
    /// The default is <see langword="false"/>: speaking is a deliberate action, and a machine in an
    /// office should not start talking on its own. The chat page reads this value when an answer has
    /// finished streaming, never while it still grows.
    /// </remarks>
    public bool AutoReadAnswers { get; set; }

    /// <summary>
        /// Embedding model used by the local knowledge index, for example
        /// <c>text-embedding-nomic-embed-text-v1.5</c>. Empty means embeddings are unavailable and the
        /// knowledge base reports that instead of failing.
        /// </summary>
        /// <remarks>
        /// The model is requested from the active provider profile, so it has to be served by the same
        /// OpenAI-compatible endpoint as the chat models.
        /// </remarks>
        public string? EmbeddingModel { get; set; }

        /// <summary>Optional data directory; empty means the default under <c>%APPDATA%</c>.</summary>
    public string? DataDirectory { get; set; }

    /// <summary>
    /// Whether the application is registered to start with the operating system. The settings page
    /// keeps the real entry in sync; a file that was edited by hand is repaired on the next save.
    /// </summary>
    public bool StartWithWindows { get; set; }

    /// <summary>
    /// Whether a start with the operating system keeps the application in the notification area
    /// instead of opening the main window. Only meaningful while <see cref="StartWithWindows"/> is set.
    /// </summary>
    public bool StartMinimized { get; set; } = true;

    /// <summary>
    /// Approved host capabilities per plugin package id, in the notation produced by
    /// <c>PluginPermissions.Format</c> (for example <c>FileSystem, Network</c>). Keys are stored
    /// lower-cased, because NuGet package ids are case-insensitive.
    /// </summary>
    /// <remarks>
    /// Only the approval is persisted — the capabilities a package requires are re-read from the
    /// package itself on every activation, so a new package version cannot inherit an approval it
    /// never asked for.
    /// </remarks>
    public Dictionary<string, string> PluginPermissions { get; set; } = [];

    /// <summary>
    /// Approved custom capabilities per plugin package id, in the namespaced notation
    /// <c>{pluginId}/{name}</c>, stored lower-cased.
    /// </summary>
    /// <remarks>
    /// Like <see cref="PluginPermissions"/> only the approval is persisted. Ids a package no longer
    /// declares are dropped when the package is inspected, so an approval cannot survive a
    /// capability the package itself removed.
    /// </remarks>
    public Dictionary<string, List<string>> PluginCustomPermissions { get; set; } = [];

    /// <summary>
    /// Configuration values the user set per plugin package id, as an opaque key/value list.
    /// Keys are stored lower-cased, because NuGet package ids are case-insensitive.
    /// </summary>
    /// <remarks>
    /// Values are persisted in plain text. Secrets such as API keys are deliberately not handled
    /// here; they belong to the encrypted profile storage.
    /// </remarks>
    public Dictionary<string, Dictionary<string, string>> PluginSettings { get; set; } = [];

    /// <summary>
    /// Configured MCP servers. Their tools are discovered on connect and added to the kernel as a
    /// plugin, which is why only the connection data is persisted — never the discovered tools.
    /// </summary>
    public List<McpServerConfiguration> McpServers { get; set; } = [];

    /// <summary>
    /// Automations that run an agent on a schedule or an event. Only the rule is persisted; the
    /// execution state lives in the run log of the trigger runner.
    /// </summary>
    public List<AgentTrigger> Triggers { get; set; } = [];

    /// <summary>
    /// Mobile access through a Telegram bot. The channel is a transport: it forwards messages to an
    /// agent and sends the answer back, it does not hold a conversation of its own.
    /// </summary>
    public TelegramChannelSettings Telegram { get; set; } = new();

    /// <summary>
    /// Plugin-qualified function names (for example <c>Window.screenshot</c>) the user allowed
    /// permanently. A tool listed here runs without asking in every session and at every approval
    /// level, including <see cref="ToolApprovalMode.Manual"/>.
    /// </summary>
    /// <remarks>
    /// The grant is stored next to the other settings instead of inside a session, because it is
    /// meant to outlive the conversation. Removing an entry here is the only way to get the
    /// question back; the tool approval dialog writes entries, the settings page removes them.
    /// </remarks>
    public List<string> GlobalToolApprovals { get; set; } = [];

    /// <summary>
    /// Gets the profile requests use by default: the one <see cref="ActiveProviderId"/> points at,
    /// or the first configured profile when that id is unknown.
    /// </summary>
    /// <returns>Always a usable reference; call <see cref="EnsureProviderProfiles"/> first.</returns>
    public ModelProviderProfile ResolveActiveProvider() => ResolveProvider(ActiveProviderId);

    /// <summary>
    /// Gets the profile with the given id, falling back to <see cref="ResolveActiveProvider"/> when
    /// the id is empty or unknown.
    /// </summary>
    /// <param name="profileId">Id to look up; may be <see langword="null"/>.</param>
    /// <returns>Always a usable reference; call <see cref="EnsureProviderProfiles"/> first.</returns>
    public ModelProviderProfile ResolveProvider(string? profileId)
    {
        EnsureProviderProfiles();

        if (!string.IsNullOrWhiteSpace(profileId))
        {
            var match = ProviderProfiles.FirstOrDefault(profile =>
                string.Equals(profile.Id, profileId, StringComparison.Ordinal));

            if (match is not null)
            {
                return match;
            }
        }

        var active = ProviderProfiles.FirstOrDefault(profile =>
            string.Equals(profile.Id, ActiveProviderId, StringComparison.Ordinal));

        return active ?? ProviderProfiles[0];
    }

    /// <summary>
    /// Makes sure the settings carry at least one usable provider profile. A file written before
    /// provider profiles existed is migrated here: its endpoint, model and key become an LM Studio
    /// profile, and the legacy values are cleared so they are not written back.
    /// </summary>
    /// <remarks>
    /// Unknown kinds, duplicate or empty ids and a missing active pointer are repaired as well, so
    /// the rest of the app can assume an intact list. Deliberately tolerant: a hand-edited file must
    /// not stop the app from starting.
    /// </remarks>
    public void EnsureProviderProfiles()
    {
        var hasLegacyValues =
            !string.IsNullOrWhiteSpace(LlmEndpoint)
            || !string.IsNullOrWhiteSpace(LlmModel)
            || !string.IsNullOrWhiteSpace(LlmApiKey);

        if (ProviderProfiles.Count == 0)
        {
            if (hasLegacyValues)
            {
                var migrated = ModelProviderProfile.CreateFor(ModelProviderKind.LmStudio);
                migrated.Endpoint = string.IsNullOrWhiteSpace(LlmEndpoint)
                    ? migrated.Endpoint
                    : LlmEndpoint.Trim();
                migrated.Model = LlmModel?.Trim() ?? string.Empty;
                migrated.ApiKey = LlmApiKey?.Trim() ?? string.Empty;
                ProviderProfiles.Add(migrated);
            }
            else
            {
                ProviderProfiles.Add(ModelProviderProfile.CreateFor(ModelProviderKind.LmStudio));
            }
        }

        // The legacy values now live in the profile; keeping them would write a second copy into
        // the file and let the old triple silently win over later edits.
        LlmEndpoint = null;
        LlmModel = null;
        LlmApiKey = null;

        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var profile in ProviderProfiles)
        {
            if (string.IsNullOrWhiteSpace(profile.Id) || !seen.Add(profile.Id))
            {
                profile.Id = Guid.NewGuid().ToString("N");
                seen.Add(profile.Id);
            }

            if (!Enum.IsDefined(profile.Kind))
            {
                profile.Kind = ModelProviderKind.LmStudio;
            }

            profile.Endpoint = profile.Endpoint?.Trim() ?? string.Empty;
            profile.Model = profile.Model?.Trim() ?? string.Empty;
            profile.DisplayName = profile.DisplayName?.Trim() ?? string.Empty;
        }

        if (string.IsNullOrWhiteSpace(ActiveProviderId)
            || ProviderProfiles.All(profile =>
                !string.Equals(profile.Id, ActiveProviderId, StringComparison.Ordinal)))
        {
            ActiveProviderId = ProviderProfiles[0].Id;
        }
    }
}
