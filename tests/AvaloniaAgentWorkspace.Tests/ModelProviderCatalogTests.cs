using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Models;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Verifies the catalog that every consumer reads the active provider from: the active profile is
/// always resolvable, saving upserts instead of duplicating, and both operations announce the
/// change so the kernel can drop its cached instance.
/// </summary>
public sealed class ModelProviderCatalogTests
{
    [Fact]
    public void ActiveProfile_OnFreshSettings_IsUsableLmStudioProfile()
    {
        var catalog = CreateCatalog(out _);

        Assert.Equal(ModelProviderKind.LmStudio, catalog.ActiveProfile.Kind);
        Assert.True(catalog.ActiveProfile.IsUsable);
    }

    [Fact]
    public void Save_NewProfile_AppendsAndRaisesChanged()
    {
        var catalog = CreateCatalog(out _);
        var raised = 0;
        catalog.Changed += (_, _) => raised++;

        var profile = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);
        catalog.Save(profile);

        Assert.Equal(2, catalog.Profiles.Count);
        Assert.Equal(1, raised);

        var stored = catalog.Find(profile.Id);
        Assert.NotNull(stored);
        Assert.NotSame(profile, stored);
        Assert.Equal(profile.Endpoint, stored!.Endpoint);
    }

    [Fact]
    public void Save_ExistingProfile_UpdatesInPlace()
    {
        var catalog = CreateCatalog(out _);
        var existing = catalog.Profiles[0];
        var clone = existing.Clone();
        clone.Endpoint = "http://localhost:5555/v1";

        catalog.Save(clone);

        Assert.Single(catalog.Profiles);
        Assert.Equal("http://localhost:5555/v1", catalog.Profiles[0].Endpoint);
        Assert.Equal(existing.Id, catalog.Profiles[0].Id);
    }

    [Fact]
    public void SetActive_SwitchesProfileAndRaisesChanged()
    {
        var catalog = CreateCatalog(out _);
        var other = ModelProviderProfile.CreateFor(ModelProviderKind.Ollama);
        catalog.Save(other);

        ModelProviderProfile? announced = null;
        catalog.Changed += (_, e) => announced = e.ActiveProfile;

        Assert.True(catalog.SetActive(other.Id));
        Assert.Equal(other.Id, catalog.ActiveProfile.Id);
        Assert.Equal(other.Id, announced!.Id);
    }

    [Fact]
    public void SetActive_UnknownId_IsIgnored()
    {
        var catalog = CreateCatalog(out _);
        var before = catalog.ActiveProfile.Id;
        var raised = 0;
        catalog.Changed += (_, _) => raised++;

        Assert.False(catalog.SetActive("not-there"));
        Assert.Equal(before, catalog.ActiveProfile.Id);
        Assert.Equal(0, raised);
    }

    [Fact]
    public void Resolve_UnknownId_FallsBackToActiveProfile()
    {
        var catalog = CreateCatalog(out _);

        var resolved = catalog.Resolve("not-there");

        Assert.Equal(catalog.ActiveProfile.Id, resolved.Id);
    }

    [Fact]
    public void SetActive_SameProfile_DoesNotRaiseChanged()
    {
        var catalog = CreateCatalog(out _);
        var raised = 0;
        catalog.Changed += (_, _) => raised++;

        Assert.False(catalog.SetActive(catalog.ActiveProfile.Id));
        Assert.Equal(0, raised);
    }

    private static ModelProviderCatalog CreateCatalog(out AppSettings settings)
    {
        settings = new AppSettings();
        settings.EnsureProviderProfiles();

        return new ModelProviderCatalog(new FakeSettingsService(settings));
    }

    private sealed class FakeSettingsService(AppSettings settings) : IAppSettingsService
    {
        public AppSettings Current { get; } = settings;

        public string SettingsPath => "memory://appsettings.user.json";

        public void Load()
        {
        }

        public void Save()
        {
        }
    }
}
