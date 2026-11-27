using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.Common.Extensions;

/// <summary>Conversions between a reach and the permission scope it grants.</summary>
public static class CapabilityScopeExtensions
{
    /// <summary>The scope a reach grants; null for <see cref="CapabilityScope.None"/>.</summary>
    public static Scope? ToScope(this CapabilityScope reach) => reach switch
    {
        CapabilityScope.Kurin => Scope.KurinWide,
        CapabilityScope.OwnGroup => Scope.OwnGroups,
        _ => null
    };
}
