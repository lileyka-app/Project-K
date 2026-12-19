using System.Diagnostics;
using Microsoft.Extensions.Logging;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

internal sealed partial class ResourceAccessInstrumentationService(
    IResourceAccessService inner,
    ILogger<ResourceAccessInstrumentationService> logger)
    : IResourceAccessService
{
    public Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid resourceKey,
        CancellationToken cancellationToken = default)
        => CheckAccessAsync(resourceType, action, resourceType, resourceKey, cancellationToken);

    public async Task<ResourceAccessDecisionModel> CheckAccessAsync(
        ResourceType resourceType,
        ResourceAction action,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();

        // Note: query-count instrumentation would ideally sit at the UnitOfWork/DbContext level;
        // this baseline logs the high-level latency per resource type.
        var decision = await inner.CheckAccessAsync(
            resourceType, action, scopeResourceType, scopeResourceKey, cancellationToken);

        sw.Stop();

        LogAccessCheckForScopedByTook(logger, resourceType, action, scopeResourceType, scopeResourceKey, sw.ElapsedMilliseconds, decision.IsAllowed, decision.Reason);

        return decision;
    }

    public async Task<ResourceAccessDecisionModel> CheckCapabilityAsync(
        KurinCapability capability,
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        var decision = await inner.CheckCapabilityAsync(capability, scopeResourceType, scopeResourceKey, cancellationToken);
        sw.Stop();

        LogCapabilityCheckForScopedByTook(logger, capability, scopeResourceType, scopeResourceKey, sw.ElapsedMilliseconds, decision.IsAllowed, decision.Reason);

        return decision;
    }

    public Task<ResourceAccessDecisionModel> CheckSeniorYouthRecordAsync(
        ResourceType resourceType,
        ResourceAction action,
        Guid memberKey,
        bool ownerMayChange = false,
        KurinCapability? capability = null,
        CancellationToken cancellationToken = default)
        => inner.CheckSeniorYouthRecordAsync(resourceType, action, memberKey, ownerMayChange, capability, cancellationToken);

    public Task<IReadOnlySet<KurinCapability>> ReachableCapabilitiesAsync(
        ResourceType scopeResourceType,
        Guid scopeResourceKey,
        CancellationToken cancellationToken = default)
        => inner.ReachableCapabilitiesAsync(scopeResourceType, scopeResourceKey, cancellationToken);

    [LoggerMessage(Level = LogLevel.Information, Message = "Access check for {ResourceType} {Action} scoped by {ScopeResourceType} {ResourceKey} took {ElapsedMs}ms. Decision: {IsAllowed}. Reason: {Reason}")]
    private static partial void LogAccessCheckForScopedByTook(ILogger logger, ResourceType resourceType, ResourceAction action, ResourceType scopeResourceType, Guid resourceKey, long elapsedMs, bool isAllowed, string reason);

    [LoggerMessage(Level = LogLevel.Information, Message = "Capability check for {Capability} scoped by {ScopeResourceType} {ResourceKey} took {ElapsedMs}ms. Decision: {IsAllowed}. Reason: {Reason}")]
    private static partial void LogCapabilityCheckForScopedByTook(ILogger logger, KurinCapability capability, ResourceType scopeResourceType, Guid resourceKey, long elapsedMs, bool isAllowed, string reason);
}
