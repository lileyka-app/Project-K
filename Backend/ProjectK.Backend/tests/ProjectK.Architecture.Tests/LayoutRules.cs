using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using FluentValidation;
using MediatR;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// Where requests lie on disk (POL-02…POL-05): <c>Modules/&lt;M&gt;/Features/&lt;Area&gt;/</c>, one request per
/// file with its validator and handler, and event handlers in the module's <c>EventHandlers/</c>. The verb
/// folders under an area gave 145 folders for 302 files, and the code drifted into private layouts from
/// there. The rest of the module's shape is <see cref="ModuleShapeRules"/>.
/// </summary>
public class LayoutRules
{
    private const string Slices = "CONTRIBUTING.md › Бекенд › «Шаблон модуля»";

    private static readonly Regex FeatureArea = new(
        @"^ProjectK\.BusinessLogic\.Modules\.(?<module>\w+)\.Features\.(?<area>\w+)$", RegexOptions.CultureInvariant);

    private static IEnumerable<Type> WrittenTypes() =>
        SourceTree.BusinessLogic.GetTypes().Where(type =>
            !type.Name.Contains('<', StringComparison.Ordinal)
            && !type.IsDefined(typeof(CompilerGeneratedAttribute), false));

    private static IEnumerable<Type> Requests() =>
        WrittenTypes().Where(type => !type.IsAbstract && !type.IsInterface && typeof(IBaseRequest).IsAssignableFrom(type));

    private static Type? Generic(Type type, Type openGeneric) =>
        type.GetInterfaces().FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == openGeneric);

    [Fact]
    public void EveryRequest_ShouldLiveDirectlyInAFeatureArea()
    {
        var offenders = Requests()
            .Where(request => request.IsNested || !FeatureArea.IsMatch(request.Namespace ?? ""))
            .Select(request => $"{request.FullName} — put it in Modules.<M>.Features.<Area>, one noun after Features, no verb or Commands/Queries folder");

        Baseline.None(offenders, $"Requests outside a feature area ({Slices}):");
    }

    [Fact]
    public void HandlersAndValidators_ShouldSitBesideTheirRequest()
    {
        var offenders = WrittenTypes()
            .Where(type => !type.IsAbstract && !type.IsInterface)
            .Select(type => (type, request:
                Generic(type, typeof(IRequestHandler<,>))?.GetGenericArguments()[0]
                ?? Generic(type, typeof(IRequestHandler<>))?.GetGenericArguments()[0]
                ?? Generic(type, typeof(IValidator<>))?.GetGenericArguments()[0]))
            .Where(pair => pair.request is not null
                && typeof(IBaseRequest).IsAssignableFrom(pair.request)
                && pair.type.Namespace != pair.request.Namespace)
            .Select(pair => $"{pair.type.FullName} serves {pair.request!.FullName} — move it into {pair.request.Namespace}, the request's own file");

        Baseline.None(offenders, $"Handlers or validators away from their request ({Slices}):");
    }

    [Fact]
    public void EveryRequest_ShouldHaveTheFileOfItsName()
    {
        var offenders = new List<string>();
        foreach (var request in Requests())
        {
            var match = FeatureArea.Match(request.Namespace ?? "");
            if (!match.Success || request.IsNested)
            {
                continue;
            }

            var name = SourceTree.SourceName(request);
            var file = $"ProjectK.BusinessLogic/Modules/{match.Groups["module"].Value}/Features/{match.Groups["area"].Value}/{name}.cs";
            var declared = SourceTree.Exists(file)
                && Regex.IsMatch(SourceTree.Read(file), $@"\b(class|record|struct)\s+{Regex.Escape(name)}\b");

            if (!declared)
            {
                offenders.Add($"{request.FullName} — declare it, its validator and its handler in {file}");
            }
        }

        Baseline.None(offenders, $"Requests that do not have a file of their own name; one request, one file ({Slices}):");
    }

    [Fact]
    public void EveryEventHandler_ShouldLiveInItsModuleEventHandlers()
    {
        var offenders = SourceTree.All
            .SelectMany(SourceTree.TopLevelTypes)
            .Where(type => !type.IsAbstract
                && (type.Name.EndsWith("EventHandler", StringComparison.Ordinal) || Generic(type, typeof(INotificationHandler<>)) is not null))
            .Where(type => !Regex.IsMatch(type.Namespace ?? "", @"^ProjectK\.BusinessLogic\.Modules\.\w+\.EventHandlers$"))
            .Select(SourceTree.SourceName);

        Baseline.HoldFile(offenders, "EventHandlerHomes", $"Event handlers outside Modules/<M>/EventHandlers/ of the module whose data they change ({Slices}):");
    }
}
