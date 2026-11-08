using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Plugins.Security;

/// <summary>
/// Thrown when a plugin package declares host capabilities the user has not approved, so the
/// package is not activated.
/// </summary>
/// <remarks>
/// Derives from <see cref="InvalidOperationException"/> because a denied activation is a runtime
/// state problem, not an argument error: callers that already handle a failed load keep working.
/// The composition of the refused package has been disposed before the exception is raised.
/// </remarks>
public sealed class PluginPermissionDeniedException : InvalidOperationException
{
    /// <summary>Initializes a new instance of the <see cref="PluginPermissionDeniedException"/> class.</summary>
    /// <param name="packageId">Package whose activation was refused.</param>
    /// <param name="required">Capabilities the package declared.</param>
    /// <param name="granted">Capabilities the user approved so far.</param>
    public PluginPermissionDeniedException(
        string packageId,
        PluginPermission required,
        PluginPermission granted)
        : base(
            $"The plugin package '{packageId}' requires {required} but only {granted} is approved; "
            + "the package was not activated.")
    {
        PackageId = packageId;
        Required = required;
        Granted = granted;
        MissingCustomPermissions = [];
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PluginPermissionDeniedException"/> class for a
    /// package that needs capabilities it declared for itself.
    /// </summary>
    /// <param name="packageId">Package whose activation was refused.</param>
    /// <param name="missingCustomPermissions">Custom ids the user has not approved.</param>
    public PluginPermissionDeniedException(
        string packageId,
        IReadOnlyList<string> missingCustomPermissions)
        : base(
            $"The plugin package '{packageId}' requires the custom capabilities "
            + $"'{string.Join(", ", missingCustomPermissions)}' but they are not approved; "
            + "the package was not activated.")
    {
        PackageId = packageId;
        Required = PluginPermission.None;
        Granted = PluginPermission.None;
        MissingCustomPermissions = missingCustomPermissions ?? [];
    }

    /// <summary>Gets the package whose activation was refused.</summary>
    public string PackageId { get; }

    /// <summary>Gets the capabilities the package declared.</summary>
    public PluginPermission Required { get; }

    /// <summary>Gets the capabilities the user approved so far.</summary>
    public PluginPermission Granted { get; }

    /// <summary>Gets the capabilities that are still missing.</summary>
    public PluginPermission Missing => Required & ~Granted;

    /// <summary>Gets the custom ids the user has not approved.</summary>
    public IReadOnlyList<string> MissingCustomPermissions { get; }
}
