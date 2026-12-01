using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ProjectK.API.Hosting;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// Every class the container builds can be built: each constructor parameter of a registered ProjectK
/// type — handlers, services, doors — is itself registered. Unit tests construct their subjects by hand,
/// so a service nobody registered passes them all and fails only on the first real request.
/// </summary>
public class DependencyRules
{
    private const string WhatGoesWhere = "CONTRIBUTING.md › Бекенд › «Що куди лягає»";

    /// <summary>What the host and the framework hand out without a line in <c>AddProjectDependencies</c>.</summary>
    private static readonly Type[] HostProvided =
    [
        typeof(IConfiguration), typeof(IServiceProvider), typeof(IServiceScopeFactory), typeof(IHostEnvironment),
        typeof(IWebHostEnvironment), typeof(ILoggerFactory), typeof(ILogger<>), typeof(IOptions<>),
        typeof(IOptionsMonitor<>), typeof(IOptionsSnapshot<>), typeof(IHostApplicationLifetime), typeof(IMemoryCache),
    ];

    [Fact]
    public void EveryRegisteredType_ShouldHaveItsConstructorDependenciesRegistered()
    {
        var services = new ServiceCollection().AddProjectDependencies(new ConfigurationBuilder().Build());
        var registered = services.Select(descriptor => descriptor.ServiceType).ToHashSet();

        bool Resolvable(Type type)
        {
            if (registered.Contains(type) || HostProvided.Contains(type))
            {
                return true;
            }

            if (!type.IsGenericType)
            {
                return false;
            }

            var definition = type.GetGenericTypeDefinition();
            return registered.Contains(definition)
                || HostProvided.Contains(definition)
                || (definition == typeof(IEnumerable<>))
                || (definition == typeof(Lazy<>) && registered.Contains(typeof(Lazy<>)) && Resolvable(type.GetGenericArguments()[0]));
        }

        var offenders = services
            .Where(descriptor => !descriptor.IsKeyedService && descriptor.ImplementationType is { } type
                && type.Namespace?.StartsWith("ProjectK.", StringComparison.Ordinal) == true && !type.IsGenericTypeDefinition)
            .Select(descriptor => descriptor.ImplementationType!)
            .Distinct()
            .SelectMany(type => type.GetConstructors()
                .OrderByDescending(constructor => constructor.GetParameters().Length)
                .Take(1)
                .SelectMany(constructor => constructor.GetParameters())
                .Where(parameter => !parameter.HasDefaultValue && !Resolvable(parameter.ParameterType))
                .Select(parameter => $"{type.FullName} needs {parameter.ParameterType.FullName}, which nothing registers"));

        Baseline.None(offenders, $"Registered types the container cannot build ({WhatGoesWhere}):");
    }
}
