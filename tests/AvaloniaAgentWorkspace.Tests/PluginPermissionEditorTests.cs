using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;
using AvaloniaAgentWorkspace.Core.Plugins.Security;
using AvaloniaAgentWorkspace.Core.Services;
using AvaloniaAgentWorkspace.Core.Settings;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

/// <summary>
/// Covers the pending-state behaviour of the permission dialog: a toggle only becomes a decision
/// when the user applies it.
/// </summary>
public sealed class PluginPermissionEditorTests
{
    private static PluginPermissionDialogRequest CreateRequest(
        PluginPermissionDeclaration? declaration = null,
        PluginPermission grantedCapabilities = PluginPermission.None,
        IReadOnlyList<string>? grantedCustomIds = null) =>
        new()
        {
            PackageId = "Some.Plugin",
            Version = "1.2.3",
            Author = "Tests",
            Description = "Beschreibung",
            Declaration = declaration ?? new PluginPermissionDeclaration(
                PluginPermission.FileSystem | PluginPermission.Network,
                [new PluginCustomPermission("some.plugin/alerts", "Alarme", "Meldet Warnungen", true)],
                []),
            GrantedCapabilities = grantedCapabilities,
            GrantedCustomIds = grantedCustomIds ?? [],
        };

    private static PluginPermissionEditor CreateEditor(PluginPermissionDialogRequest request) =>
        new(request, new FakeLocalizationService());

    [Fact]
    public void Constructor_BuildsFixedRowsThenCustomRows()
    {
        var editor = CreateEditor(CreateRequest());

        Assert.Equal(3, editor.Toggles.Count);
        Assert.False(editor.Toggles[0].IsCustom);
        Assert.True(editor.HasToggles);
        Assert.Equal("some.plugin/alerts", editor.Toggles[2].CustomId);
        Assert.True(editor.Toggles[2].IsDestructive);
    }

    [Fact]
    public void Constructor_ReflectsTheCurrentApproval()
    {
        var editor = CreateEditor(CreateRequest(
            grantedCapabilities: PluginPermission.FileSystem,
            grantedCustomIds: ["some.plugin/alerts"]));

        Assert.True(editor.Toggles[0].IsGranted);
        Assert.False(editor.Toggles[1].IsGranted);
        Assert.True(editor.Toggles[2].IsGranted);
        Assert.False(editor.IsDirty);
    }

    [Fact]
    public void TogglingARow_NeitherPersistsNorLosesThePreviousState()
    {
        var permissions = CreatePermissions();
        permissions.SetGranted("Some.Plugin", PluginPermission.FileSystem);

        var editor = CreateEditor(CreateRequest(
            grantedCapabilities: PluginPermission.FileSystem));
        var raiseNames = RaiseNames(editor);
        var dirtyChanges = 0;
        editor.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(PluginPermissionEditor.IsDirty))
            {
                dirtyChanges++;
            }
        };

        editor.Toggles[1].IsGranted = true;

        Assert.True(editor.IsDirty);
        Assert.Contains(nameof(PluginPermissionEditor.IsDirty), raiseNames);
        Assert.Equal(1, dirtyChanges);

        // Nothing was persisted yet.
        Assert.Equal(PluginPermission.FileSystem, permissions.GetGranted("Some.Plugin"));
        Assert.Empty(permissions.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void Cancel_RestoresNothingBecauseNothingWasPersisted()
    {
        var permissions = CreatePermissions();
        permissions.SetGranted("Some.Plugin", PluginPermission.FileSystem);

        var editor = CreateEditor(CreateRequest(
            grantedCapabilities: PluginPermission.FileSystem));
        editor.Toggles[1].IsGranted = true;

        editor.Cancel();

        Assert.Equal(PluginPermission.FileSystem, permissions.GetGranted("Some.Plugin"));
        Assert.Empty(permissions.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void Apply_PersistsFixedAndCustomSelection()
    {
        var permissions = CreatePermissions();
        var editor = CreateEditor(CreateRequest());
        editor.Toggles[0].IsGranted = true;
        editor.Toggles[2].IsGranted = true;

        editor.Apply(permissions);

        Assert.Equal(PluginPermission.FileSystem, permissions.GetGranted("Some.Plugin"));
        Assert.Equal(["some.plugin/alerts"], permissions.GetGrantedCustom("Some.Plugin"));
        Assert.Equal(
            ["some.plugin/alerts"],
            editor.Selection.CustomIds);
        Assert.Equal(PluginPermission.FileSystem, editor.Selection.Capabilities);
    }

    [Fact]
    public void Apply_WithNothingSelected_WithdrawsEverything()
    {
        var permissions = CreatePermissions();
        permissions.SetGranted("Some.Plugin", PluginPermission.Network | PluginPermission.FileSystem);
        permissions.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        var editor = CreateEditor(CreateRequest(
            grantedCapabilities: PluginPermission.Network | PluginPermission.FileSystem,
            grantedCustomIds: ["some.plugin/alerts"]));

        editor.Toggles[0].IsGranted = false;
        editor.Toggles[1].IsGranted = false;
        editor.Toggles[2].IsGranted = false;

        editor.Apply(permissions);

        Assert.Equal(PluginPermission.None, permissions.GetGranted("Some.Plugin"));
        Assert.Empty(permissions.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void RevokeAll_ClearsEveryToggleButWaitsForApply()
    {
        var permissions = CreatePermissions();
        permissions.SetGranted("Some.Plugin", PluginPermission.FileSystem);
        permissions.SetGrantedCustom("Some.Plugin", ["some.plugin/alerts"]);

        var editor = CreateEditor(CreateRequest(
            grantedCapabilities: PluginPermission.FileSystem,
            grantedCustomIds: ["some.plugin/alerts"]));

        editor.RevokeAll();

        Assert.All(editor.Toggles, toggle => Assert.False(toggle.IsGranted));
        Assert.True(editor.IsDirty);

        // The approval itself is untouched until the user applies the pending decision.
        Assert.True(editor.HasAnyGrant);
        Assert.Equal(PluginPermission.FileSystem, permissions.GetGranted("Some.Plugin"));

        editor.Apply(permissions);

        Assert.Equal(PluginPermission.None, permissions.GetGranted("Some.Plugin"));
        Assert.Empty(permissions.GetGrantedCustom("Some.Plugin"));
    }

    [Fact]
    public void SetAll_TargetsOnlyTheRequestedKind()
    {
        var editor = CreateEditor(CreateRequest());

        editor.SetAll(isCustom: true, isGranted: true);

        Assert.False(editor.Toggles[0].IsGranted);
        Assert.False(editor.Toggles[1].IsGranted);
        Assert.True(editor.Toggles[2].IsGranted);
    }

    [Fact]
    public void InvalidDeclarations_AreReportedWithLocalizedText()
    {
        var request = new PluginPermissionDialogRequest
        {
            PackageId = "Some.Plugin",
            Version = "1.0.0",
            Declaration = new PluginPermissionDeclaration(
                PluginPermission.None,
                [],
                ["foreign.plugin/alerts"]),
        };

        var editor = CreateEditor(request);

        Assert.True(editor.HasInvalidDeclarations);
        Assert.Contains("foreign.plugin/alerts", editor.InvalidText);
        Assert.False(editor.HasToggles);
    }

    [Fact]
    public void Constructor_WithoutDeclaration_HasNoRows()
    {
        var request = new PluginPermissionDialogRequest
        {
            PackageId = "Some.Plugin",
            Version = "1.0.0",
        };

        var editor = CreateEditor(request);

        Assert.False(editor.HasToggles);
        Assert.False(editor.HasAuthor);
        Assert.False(editor.HasDescription);
        Assert.Equal("Some.Plugin", editor.PackageId);
    }

    private static PluginPermissionService CreatePermissions() =>
        new(new RecordingSettingsService());

    private static List<string?> RaiseNames(INotifyPropertyChanged target)
    {
        var names = new List<string?>();
        target.PropertyChanged += (_, args) => names.Add(args.PropertyName);

        return names;
    }

    /// <summary>Localization stub that echoes the key so tests can assert on stable text.</summary>
    private sealed class FakeLocalizationService : ILocalizationService
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public event EventHandler<CultureChangedEventArgs>? CultureChanged;

        public string this[string key] => key;

        public CultureInfo CurrentCulture => CultureInfo.InvariantCulture;

        public IReadOnlyList<CultureInfo> AvailableCultures => [CultureInfo.InvariantCulture];

        public void SetCulture(string cultureName)
        {
        }

        public void SetCulture(CultureInfo culture) => CultureChanged?.Invoke(
            this,
            new CultureChangedEventArgs(culture));

        public string Get(string key, params object?[] arguments) =>
            arguments.Length == 0
                ? key
                : key + ":" + string.Join(",", arguments);

        internal void Raise() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
    }

    /// <summary>Settings service that only counts saves.</summary>
    private sealed class RecordingSettingsService : IAppSettingsService
    {
        public AppSettings Current { get; } = new();

        public int SaveCount { get; private set; }

        public string SettingsPath => Path.Combine(Path.GetTempPath(), "appsettings.user.json");

        public void Load()
        {
        }

        public void Save() => SaveCount++;
    }
}
