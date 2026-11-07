using System;
using System.ComponentModel;
using System.Globalization;
using Microsoft.SemanticKernel;

namespace AvaloniaAgentWorkspace.Core.Plugins.BuiltIn;

/// <summary>
/// Time and date functions for Semantic Kernel.
/// Runs without an LLM and without network access.
/// </summary>
public sealed class TimePlugin
{
    /// <summary>Current time as an ISO-8601 string including the UTC offset.</summary>
    /// <param name="timeZoneId">Optional zone name (IANA such as <c>Europe/Berlin</c> or Windows such as <c>W. Europe Standard Time</c>).</param>
    [KernelFunction("get_current_time")]
    [Description("Returns the current time as an ISO-8601 string including the UTC offset. Optional parameter 'timeZoneId' accepts an IANA (Europe/Berlin) or Windows (W. Europe Standard Time) time zone name.")]
    public string GetCurrentTime(string? timeZoneId = null)
    {
        var now = GetNow(timeZoneId);
        return now.ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);
    }

    /// <summary>Current date in ISO format (<c>yyyy-MM-dd</c>).</summary>
    [KernelFunction("get_current_date")]
    [Description("Returns the current date as an ISO-8601 date string (yyyy-MM-dd). Optional parameter 'timeZoneId' accepts an IANA or Windows time zone name.")]
    public string GetCurrentDate(string? timeZoneId = null)
    {
        var now = GetNow(timeZoneId);
        return now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>Current weekday name in the language of the supplied culture.</summary>
    [KernelFunction("get_current_weekday")]
    [Description("Returns the current weekday name. Optional parameter 'timeZoneId' accepts an IANA or Windows time zone name; optional parameter 'culture' accepts a culture code such as 'de-DE' or 'en-US'.")]
    public string GetCurrentWeekday(string? timeZoneId = null, string? culture = null)
    {
        var now = GetNow(timeZoneId);
        var cultureInfo = ResolveCulture(culture);
        return now.ToString("dddd", cultureInfo);
    }

    private static DateTimeOffset GetNow(string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return DateTimeOffset.Now;
        }

        var zone = ResolveTimeZone(timeZoneId);
        return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
    }

    private static TimeZoneInfo ResolveTimeZone(string timeZoneId)
    {
        var id = timeZoneId.Trim();

        if (!TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
        {
            // Windows only knows Windows IDs, Linux/macOS mostly only IANA IDs.
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(id, out var windowsId)
                && TimeZoneInfo.TryFindSystemTimeZoneById(windowsId, out zone))
            {
                return zone;
            }

            if (TimeZoneInfo.TryConvertWindowsIdToIanaId(id, out var ianaId)
                && TimeZoneInfo.TryFindSystemTimeZoneById(ianaId, out zone))
            {
                return zone;
            }

            throw new ArgumentException($"Unknown time zone id '{id}'.", nameof(timeZoneId));
        }

        return zone;
    }

    private static CultureInfo ResolveCulture(string? culture)
    {
        if (string.IsNullOrWhiteSpace(culture))
        {
            return CultureInfo.CurrentCulture;
        }

        try
        {
            return CultureInfo.GetCultureInfo(culture.Trim());
        }
        catch (CultureNotFoundException exception)
        {
            throw new ArgumentException($"Unknown culture '{culture}'.", nameof(culture), exception);
        }
    }
}
