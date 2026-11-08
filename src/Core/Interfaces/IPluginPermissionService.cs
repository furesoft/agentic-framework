using System;
using System.Collections.Generic;
using AvaloniaAgentWorkspace.Core.Plugins.Contracts;

namespace AvaloniaAgentWorkspace.Core.Interfaces;

/// <summary>
/// Keeps the host capabilities the user approved per plugin package and answers whether a package
/// may be activated.
/// </summary>
/// <remarks>
/// Approvals are stored in the settings file, so a decision survives a restart. Package ids are
/// compared case-insensitively — NuGet ids are case-insensitive, and a difference in casing must
/// not grant a second, unreviewed approval.
/// </remarks>
public interface IPluginPermissionService
{
    /// <summary>Raised after an approval was granted or revoked.</summary>
    event EventHandler? PermissionsChanged;

    /// <summary>Gets the capabilities approved for a package.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <returns>The approved capabilities, or <see cref="PluginPermission.None"/>.</returns>
    PluginPermission GetGranted(string packageId);

    /// <summary>Determines whether the approved capabilities cover what a package requires.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="required">Capabilities the package declared.</param>
    /// <returns>
    /// <see langword="true"/> when the package may be activated; a package requiring
    /// <see cref="PluginPermission.None"/> is always allowed.
    /// </returns>
    bool IsGranted(string packageId, PluginPermission required);

    /// <summary>
    /// Approves capabilities for a package and persists the decision. Approving again only adds to
    /// what was approved before, so an incremental approval never withdraws an existing one.
    /// </summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="permissions">Capabilities to approve.</param>
    void Grant(string packageId, PluginPermission permissions);

    /// <summary>
    /// Replaces the approval of a package with exactly the given capabilities and persists the
    /// decision. Used by the per-plugin settings, where every capability is toggled on its own.
    /// </summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="permissions">
    /// The capabilities to approve. <see cref="PluginPermission.None"/> removes the approval
    /// entirely, so the settings file never carries an entry that grants nothing.
    /// </param>
    void SetGranted(string packageId, PluginPermission permissions);

    /// <summary>Gets the custom capabilities approved for a package.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <returns>The approved custom ids in their persisted notation; empty when nothing is approved.</returns>
    IReadOnlyList<string> GetGrantedCustom(string packageId);

    /// <summary>Determines whether the approved custom capabilities cover every required id.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="required">Custom ids the package declared; an empty sequence is always covered.</param>
    /// <returns><see langword="true"/> when every required id is approved.</returns>
    bool IsCustomGranted(string packageId, IEnumerable<string> required);

    /// <summary>
    /// Replaces the approved custom capabilities of a package with exactly the given ids and
    /// persists the decision. An empty sequence removes the entry, so the settings file never
    /// carries an entry that grants nothing.
    /// </summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <param name="customIds">Custom ids to approve.</param>
    void SetGrantedCustom(string packageId, IEnumerable<string> customIds);

    /// <summary>Determines whether any capability — fixed or custom — is approved for a package.</summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <returns><see langword="true"/> when there is an approval to withdraw.</returns>
    bool HasAnyGrant(string packageId);

    /// <summary>
    /// Withdraws every approval of a package — fixed capabilities and custom capabilities — and
    /// persists the decision.
    /// </summary>
    /// <param name="packageId">NuGet package id.</param>
    /// <returns><see langword="true"/> when an approval was removed, otherwise <see langword="false"/>.</returns>
    bool Revoke(string packageId);
}
