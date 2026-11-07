using System;
using System.Linq;
using System.Text.Json;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the provider-profile layer: legacy settings migrate losslessly into an LM Studio
/// profile, unknown data never breaks loading, and a profile change is visible in the fingerprint
/// the kernel service uses to decide whether it has to rebuild.
/// </summary>
public sealed class ModelProviderProfileTests
{
    [Fact]
    public void EnsureProviderProfiles_MigratesLegacyTriple()
    {
        var settings = new AppSettings
        {
            LlmEndpoint = "http://localhost:4321/v1",
            LlmModel = "mistral",
            LlmApiKey = "legacy-key",
        };

        settings.EnsureProviderProfiles();

        var profile = Assert.Single(settings.ProviderProfiles);
        Assert.Equal(ModelProviderKind.LmStudio, profile.Kind);
        Assert.Equal("http://localhost:4321/v1", profile.Endpoint);
        Assert.Equal("mistral", profile.Model);
        Assert.Equal("legacy-key", profile.ApiKey);
        Assert.Equal(profile.Id, settings.ActiveProviderId);

        // The legacy values are only a migration input; they must not be written back.
        Assert.Null(settings.LlmEndpoint);
        Assert.Null(settings.LlmModel);
        Assert.Null(settings.LlmApiKey);
    }

    [Fact]
    public void EnsureProviderProfiles_WithoutLegacyValues_CreatesUsableDefaults()
    {
        var settings = new AppSettings();

        settings.EnsureProviderProfiles();

        var profile = Assert.Single(settings.ProviderProfiles);
        Assert.Equal(ModelProviderKind.LmStudio, profile.Kind);
        Assert.Equal(ModelProviderDefaults.LmStudioEndpoint, profile.Endpoint);
        Assert.Equal(ModelProviderDefaults.For(ModelProviderKind.LmStudio).PlaceholderModel, profile.EffectiveModel);
        Assert.True(profile.IsUsable);
    }

    [Fact]
    public void EnsureProviderProfiles_IsIdempotent()
    {
        var settings = new AppSettings();

        settings.EnsureProviderProfiles();
        var firstId = settings.ProviderProfiles[0].Id;
        settings.EnsureProviderProfiles();

        Assert.Single(settings.ProviderProfiles);
        Assert.Equal(firstId, settings.ProviderProfiles[0].Id);
    }

    [Fact]
    public void EnsureProviderProfiles_RepairsDuplicateAndMissingIds()
    {
        var settings = new AppSettings
        {
            ProviderProfiles =
            [
                new ModelProviderProfile { Id = string.Empty },
                new ModelProviderProfile { Id = string.Empty },
            ],
        };

        settings.EnsureProviderProfiles();

        Assert.All(settings.ProviderProfiles, p => Assert.False(string.IsNullOrWhiteSpace(p.Id)));
        Assert.Equal(2, settings.ProviderProfiles.Select(p => p.Id).Distinct().Count());
    }

    [Fact]
    public void EnsureProviderProfiles_ResetsUnknownActiveProviderId()
    {
        var settings = new AppSettings { ActiveProviderId = "does-not-exist" };

        settings.EnsureProviderProfiles();

        Assert.Equal(settings.ProviderProfiles[0].Id, settings.ActiveProviderId);
    }

    [Theory]
    [InlineData("Ollama", ModelProviderKind.Ollama)]
    [InlineData("openrouter", ModelProviderKind.OpenRouter)]
    [InlineData("OpenAiCompatible", ModelProviderKind.OpenAiCompatible)]
    [InlineData("42", ModelProviderKind.LmStudio)]
    [InlineData("SomethingElse", ModelProviderKind.LmStudio)]
    public void Kind_UnknownOrForeignValue_FallsBackToLmStudio(string raw, ModelProviderKind expected)
    {
        var json = $$"""{"kind": {{JsonString(raw)}}}""";

        var profile = JsonSerializer.Deserialize<ModelProviderProfile>(json, SerializerOptions);

        Assert.NotNull(profile);
        Assert.Equal(expected, profile!.Kind);
    }

    [Fact]
    public void Kind_MissingValue_FallsBackToLmStudio()
    {
        var profile = JsonSerializer.Deserialize<ModelProviderProfile>("{}", SerializerOptions);

        Assert.NotNull(profile);
        Assert.Equal(ModelProviderKind.LmStudio, profile!.Kind);
    }

    [Fact]
    public void Roundtrip_KeepsProfilesAndActiveId()
    {
        var settings = new AppSettings();
        settings.EnsureProviderProfiles();

        var openRouter = ModelProviderProfile.CreateFor(ModelProviderKind.OpenRouter);
        openRouter.DisplayName = "Team gateway";
        openRouter.Model = "openai/gpt-4o-mini";
        settings.ProviderProfiles.Add(openRouter);
        settings.ActiveProviderId = openRouter.Id;

        var json = JsonSerializer.Serialize(settings, SerializerOptions);
        var restored = JsonSerializer.Deserialize<AppSettings>(json, SerializerOptions);

        Assert.NotNull(restored);
        Assert.Equal(settings.ProviderProfiles.Count, restored!.ProviderProfiles.Count);
        Assert.Equal(openRouter.Id, restored.ActiveProviderId);

        var restoredActive = restored.ResolveActiveProvider();
        Assert.Equal(ModelProviderKind.OpenRouter, restoredActive.Kind);
        Assert.Equal("Team gateway", restoredActive.DisplayName);
        Assert.Equal("openai/gpt-4o-mini", restoredActive.Model);
    }

    [Fact]
    public void Roundtrip_DoesNotWritePlainTextApiKey()
    {
        var settings = new AppSettings();
        settings.EnsureProviderProfiles();
        settings.ResolveActiveProvider().ApiKey = "super-secret";

        var json = JsonSerializer.Serialize(settings, SerializerOptions);

        Assert.DoesNotContain("super-secret", json);
    }

    [Fact]
    public void Fingerprint_ChangesWithEveryKernelRelevantValue()
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.LmStudio);
        var baseline = profile.Fingerprint;

        profile.Endpoint = "http://localhost:9999/v1";
        var afterEndpoint = profile.Fingerprint;
        profile.Endpoint = ModelProviderDefaults.LmStudioEndpoint;

        profile.Model = "other-model";
        var afterModel = profile.Fingerprint;
        profile.Model = string.Empty;

        profile.ApiKey = "new-key";
        var afterKey = profile.Fingerprint;
        profile.ApiKey = string.Empty;

        profile.Headers["X-Test"] = "1";
        var afterHeaders = profile.Fingerprint;

        Assert.NotEqual(baseline, afterEndpoint);
        Assert.NotEqual(baseline, afterModel);
        Assert.NotEqual(baseline, afterKey);
        Assert.NotEqual(baseline, afterHeaders);
    }

    [Fact]
    public void Fingerprint_IdenticalProfiles_AreEqual()
    {
        var left = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);
        var right = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);

        Assert.NotEqual(left.Id, right.Id);
        Assert.Equal(left.Fingerprint, right.Fingerprint);
    }

    [Fact]
    public void GetEffectiveHeaders_OpenRouter_AddsAttributionDefaults()
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.OpenRouter);

        var headers = profile.GetEffectiveHeaders();

        Assert.Equal("Avalonia Agent Workspace", headers["X-Title"]);
        Assert.Contains("HTTP-Referer", headers.Keys);
    }

    [Fact]
    public void GetEffectiveHeaders_OwnEntryOverridesDefault()
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.OpenRouter);
        profile.Headers["x-title"] = "Custom";
        profile.Headers["  "] = "ignored";

        var headers = profile.GetEffectiveHeaders();

        Assert.Equal("Custom", headers["X-Title"]);
        Assert.DoesNotContain(headers.Keys, k => string.IsNullOrWhiteSpace(k));
    }

    [Fact]
    public void IsUsable_CloudProviderWithoutKey_IsFalse()
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.OpenRouter);

        Assert.False(profile.IsUsable);

        profile.Model = "openai/gpt-4o-mini";
        Assert.False(profile.IsUsable);

        profile.ApiKey = "key";
        Assert.True(profile.IsUsable);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("localhost:1234")]
    [InlineData("ftp://localhost/v1")]
    public void TryGetEndpointUri_UnusableEndpoint_IsFalse(string endpoint)
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.LmStudio);
        profile.Endpoint = endpoint;

        Assert.False(profile.TryGetEndpointUri(out _));
    }

    [Fact]
    public void DisplayNameOrKind_UsesKindWhenNameIsBlank()
    {
        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);

        Assert.Equal(nameof(ModelProviderKind.Ollama), profile.DisplayNameOrKind);

        profile.DisplayName = "  Home server  ";

        Assert.Equal("Home server", profile.DisplayNameOrKind);
    }

    [Fact]
    public void CopyFrom_KeepsIdentityAndReplacesValues()
    {
        var target = ModelProviderProfile.CreateFor(ModelProviderKind.LmStudio);
        var source = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);
        source.DisplayName = "Local Ollama";
        source.Model = "llama3";

        target.CopyFrom(source);

        Assert.Equal(ModelProviderKind.Ollama, target.Kind);
        Assert.Equal("Local Ollama", target.DisplayName);
        Assert.Equal("llama3", target.Model);
    }

    private static JsonSerializerOptions SerializerOptions { get; } = new(JsonSerializerDefaults.Web);

    private static string JsonString(string raw) => JsonSerializer.Serialize(raw);
}
