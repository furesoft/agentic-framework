using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using AvaloniaAgentWorkspace.Core.Interfaces;
using AvaloniaAgentWorkspace.Core.Localization;
using Xunit;

namespace AvaloniaAgentWorkspace.Tests;

public sealed class LocalizationTests
{
    private static LocalizationService CreateService() => new(new LocalizationOptions());

    [Fact]
    public void AllCatalogsContainTheSameKeys()
    {
        var service = CreateService();
        var cultures = service.AvailableCultures.Select(culture => culture.Name).ToList();

        Assert.Contains("en", cultures);
        Assert.Contains("de", cultures);

        var referenceKeys = service.GetCatalog("en").Keys.OrderBy(key => key, StringComparer.Ordinal).ToList();
        Assert.NotEmpty(referenceKeys);

        foreach (var culture in cultures)
        {
            var keys = service.GetCatalog(culture).Keys.OrderBy(key => key, StringComparer.Ordinal).ToList();
            var missing = referenceKeys.Except(keys, StringComparer.Ordinal).ToList();
            var surplus = keys.Except(referenceKeys, StringComparer.Ordinal).ToList();

            Assert.True(missing.Count == 0, $"Culture '{culture}' is missing keys: {string.Join(", ", missing)}");
            Assert.True(surplus.Count == 0, $"Culture '{culture}' has unknown keys: {string.Join(", ", surplus)}");
        }
    }

    [Fact]
    public void NoCatalogContainsEmptyValues()
    {
        var service = CreateService();

        foreach (var culture in service.AvailableCultures)
        {
            var catalog = service.GetCatalog(culture.Name);
            var empty = catalog.Where(pair => string.IsNullOrWhiteSpace(pair.Value)).Select(pair => pair.Key).ToList();

            Assert.True(empty.Count == 0,
                $"Culture '{culture.Name}' has empty values for: {string.Join(", ", empty)}");
        }
    }

    [Fact]
    public void SetCultureSwitchesTranslationAtRuntime()
    {
        var service = CreateService();

        service.SetCulture("en");
        var english = service["Nav.Chat"];

        service.SetCulture("de");
        var german = service["Nav.Chat"];

        Assert.Equal("Chat", english);
        Assert.Equal("Chat", german);
        Assert.NotEqual(english, service["Settings.Description"]);
    }

    [Fact]
    public void SetCultureRaisesCultureChangedAndIndexerNotification()
    {
        var service = CreateService();
        service.SetCulture("en");

        var changed = new List<string>();
        service.PropertyChanged += (_, args) => changed.Add(args.PropertyName ?? string.Empty);

        var cultureEvents = 0;
        void Handler(object? sender, CultureChangedEventArgs e) => cultureEvents++;
        service.CultureChanged += Handler;

        service.SetCulture("de");

        Assert.Equal(1, cultureEvents);
        Assert.Contains("Item[]", changed);
        Assert.Contains(nameof(service.CurrentCulture), changed);

        service.CultureChanged -= Handler;
        service.SetCulture("en");
        Assert.Equal(1, cultureEvents);
    }

    [Fact]
    public void UnknownKeyFallsBackToKeyItself()
    {
        var service = CreateService();
        service.SetCulture("de");

        Assert.Equal("Does.Not.Exist", service["Does.Not.Exist"]);
    }

    [Fact]
    public void GetWithoutArgumentsReturnsCatalogValue()
    {
        var service = CreateService();
        service.SetCulture("en");

        Assert.Equal(service["Errors.Unknown"], service.Get("Errors.Unknown"));
    }

    [Theory]
    [InlineData("de", "de")]
    [InlineData("de-DE", "de")]
    [InlineData("en-GB", "en")]
    [InlineData("fr-FR", "en")]
    public void ResolveStartupCultureFallsBackAsExpected(string preferred, string expected)
    {
        var available = new List<CultureInfo>
        {
            CultureInfo.GetCultureInfo("en"),
            CultureInfo.GetCultureInfo("de"),
        };

        var result = LocalizationService.ResolveStartupCulture(preferred, available);

        Assert.Equal(expected, result);
    }

    [Fact]
    public void ResolveStartupCultureUsesSystemCultureWhenNothingIsConfigured()
    {
        var available = new List<CultureInfo>
        {
            CultureInfo.GetCultureInfo("en"),
            CultureInfo.GetCultureInfo("de"),
        };

        var result = LocalizationService.ResolveStartupCulture(null, available, CultureInfo.GetCultureInfo("de-CH"));

        Assert.Equal("de", result);
    }

    [Fact]
    public void EveryAvailableCultureProvidesALanguageName()
    {
        var service = CreateService();

        foreach (var culture in service.AvailableCultures)
        {
            var key = $"Language.{culture.Name}";

            Assert.True(
                !string.Equals(service[key], key, StringComparison.Ordinal),
                $"Culture '{culture.Name}' has no '{key}' entry in its catalog.");
        }
    }

    [Fact]
    public void LanguageNamesFollowTheActiveCulture()
    {
        var service = CreateService();

        service.SetCulture("en");
        var english = service["Language.de"];

        service.SetCulture("de");
        var german = service["Language.de"];

        Assert.Equal("German", english);
        Assert.Equal("Deutsch", german);
    }

    [Fact]
    public void ViewNotFoundMessageIsLocalizedAndFormatted()
    {
        var service = CreateService();

        service.SetCulture("de");
        var german = service.Get("Errors.ViewNotFound", "App.Views.MissingView");

        service.SetCulture("en");
        var english = service.Get("Errors.ViewNotFound", "App.Views.MissingView");

        Assert.Contains("App.Views.MissingView", german, StringComparison.Ordinal);
        Assert.Contains("App.Views.MissingView", english, StringComparison.Ordinal);
        Assert.NotEqual(german, english);
    }
}
