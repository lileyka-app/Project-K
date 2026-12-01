using System.Reflection;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using ProjectK.API.Controllers.DemoModule;
using ProjectK.API.Controllers.DevModule;
using ProjectK.API.Controllers.TestModule;

namespace ProjectK.API.Hosting;

/// <summary>
/// Takes the demo entry controller out of the application model. Registered on every tier that is
/// not Demo, so that a password-less sign-in exists only where the data is a nightly-reset fixture.
/// </summary>
public sealed class DemoOnlyControllerFeatureProvider : IApplicationFeatureProvider<ControllerFeature>
{
    public const string Tier = "Demo";

    public static bool Allows(string environmentName) => string.Equals(environmentName, Tier, StringComparison.OrdinalIgnoreCase);

    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        feature.Controllers.Remove(typeof(DemoController).GetTypeInfo());
    }
}

/// <summary>
/// Takes the dev tools controller out of the application model. Registered on every tier that is
/// not one of <see cref="Tiers"/>, so that a deployed instance has no such routes at all — the
/// role switcher signs people in without a password, and that must never be a question of one
/// missing attribute.
/// </summary>
public sealed class DevOnlyControllerFeatureProvider : IApplicationFeatureProvider<ControllerFeature>
{
    /// <summary>Where the dev tools exist: the tiers that are wiped or shown to testers, never to a live kurin.</summary>
    public static readonly string[] Tiers = ["Development", "E2E", "Tailscale"];

    public static bool Allows(string environmentName) => Tiers.Contains(environmentName, StringComparer.OrdinalIgnoreCase);

    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        feature.Controllers.Remove(typeof(DevToolsController).GetTypeInfo());
    }
}

/// <summary>
/// Takes the e2e fixture controller out of the application model. Registered in every environment
/// except E2E, so that outside the test stack its routes are absent rather than answered by the
/// controller's own environment check.
/// </summary>
public sealed class E2EOnlyControllerFeatureProvider : IApplicationFeatureProvider<ControllerFeature>
{
    public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
    {
        feature.Controllers.Remove(typeof(E2ETestController).GetTypeInfo());
    }
}
