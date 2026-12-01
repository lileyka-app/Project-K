using ProjectK.Common.Models.Shared;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// ARCH level 1: a class name ends in its role, and there are few roles. 202 endings had grown in the
/// backend, each a reader wondering what the class does; the target is the short list below. Entities,
/// enums and events are named by the noun alone.
/// </summary>
public class RoleRules
{
    private const string Roles = "CONTRIBUTING.md › Бекенд › «Один механізм на питання»";
    private const string Vocabulary = "CONTRIBUTING.md › Бекенд › «Словник імен»";

    /// <summary>The domain roles, then the technical ones that repeat a framework base type.</summary>
    public static readonly string[] RoleSuffixes =
    [
        "Command", "Query", "Validator", "CommandHandler", "QueryHandler", "Mapping", "Service", "Rules", "Model",
        "Module", "EventHandler", "Repository", "UnitOfWork", "Dto", "Request", "Errors", "Options",
        "Controller", "Middleware", "Filter", "Attribute", "Behavior", "Interceptor", "BackgroundService",
        "Converter", "Exception", "Extensions", "DbContext", "DbContextFactory", "Configuration", "Seeder",
        "Policies", "Cookie", "ControllerFeatureProvider", "Enricher", "Sink", "TelemetryInitializer",
    ];

    /// <summary>What a static class may be: a rule, a mapping, extension methods, error codes, or host wiring.</summary>
    private static readonly string[] StaticSuffixes = ["Rules", "Mapping", "Extensions", "Errors", "Policies", "Cookie"];

    /// <summary>Static classes named for what they are: the host entry, its wiring, and the failures of <c>ServiceResult&lt;T&gt;</c>.</summary>
    private static readonly string[] OwnNames = ["Program", "DependencyInjection", "ServiceResult"];

    /// <summary>Named in CONTRIBUTING itself: the one result type, the caller and the person from the token, the event bus with its event and envelope, the transaction.</summary>
    private static readonly string[] NamedInTheRules =
    [
        "ProjectK.Common.Models.Shared.ServiceResult",
        "ProjectK.Common.Models.Shared.ServiceResult",
        "ProjectK.Common.Contracts.Shared.ICurrentUserContext",
        "ProjectK.Common.Contracts.Shared.IDomainEventPublisher",
        "ProjectK.Common.Contracts.Shared.IDomainEvent",
        "ProjectK.Common.Contracts.Shared.ICurrentMember",
        "ProjectK.Common.Contracts.Shared.IUnitOfWorkTransaction",
        "ProjectK.BusinessLogic.Shared.Models.DomainEventNotification",
    ];

    private static readonly string[] NounNamespaces = ["ProjectK.Common.Entities", "ProjectK.Common.Enums", "ProjectK.Common.Events"];

    public static IEnumerable<Type> WrittenTypes() =>
        SourceTree.All
            .SelectMany(SourceTree.TopLevelTypes)
            .Where(type => !type.Namespace!.Contains(".Migrations", StringComparison.Ordinal));

    public static string Name(Type type)
    {
        var name = SourceTree.SourceName(type);
        return type.IsInterface && name.Length > 1 && name[0] == 'I' && char.IsUpper(name[1]) ? name[1..] : name;
    }

    private static bool IsNoun(Type type) =>
        NounNamespaces.Any(ns => type.Namespace == ns || type.Namespace!.StartsWith(ns + ".", StringComparison.Ordinal));

    [Fact]
    public void EveryType_ShouldEndInItsRole()
    {
        var offenders = WrittenTypes()
            .Where(type => !IsNoun(type)
                && !OwnNames.Contains(type.Name, StringComparer.Ordinal)
                && !NamedInTheRules.Contains(SourceTree.SourceNameWithNamespace(type), StringComparer.Ordinal)
                && !RoleSuffixes.Any(suffix => Name(type).EndsWith(suffix, StringComparison.Ordinal)))
            .Select(SourceTree.SourceName);

        Baseline.None(
            offenders,
            $"Types that end in no role ({string.Join(", ", RoleSuffixes)}); "
            + $"a class with dependencies is …Service, a static one …Rules, data made with new …Model ({Roles}, {Vocabulary}):");
    }

    [Fact]
    public void EveryStaticClass_ShouldBeARuleAMappingOrExtensions()
    {
        var offenders = WrittenTypes()
            .Where(SourceTree.IsStatic)
            .Where(type => !OwnNames.Contains(type.Name, StringComparer.Ordinal)
                && !StaticSuffixes.Any(suffix => type.Name.EndsWith(suffix, StringComparison.Ordinal)))
            .Select(SourceTree.SourceName);

        Baseline.None(
            offenders,
            $"Static classes that are not {string.Join(", ", StaticSuffixes)}: labels and constant strings are …Rules too, "
            + $"and a static class that writes is a …Service ({Vocabulary}):");
    }
}
