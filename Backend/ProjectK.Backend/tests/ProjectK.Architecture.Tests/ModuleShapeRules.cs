using System.Text.RegularExpressions;
using MediatR;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// ARCH level 3: one shape for every module. <c>Features/&lt;Area&gt;/</c> for the requests,
/// <c>Services/</c>, <c>Rules/</c>, <c>Models/</c>, <c>EventHandlers/</c> around them, and at the root only the
/// module's door <c>&lt;M&gt;Module</c> and its <c>&lt;M&gt;Errors</c>. The folder says what is in it and the
/// ending says what it is, so the two have to agree.
/// </summary>
public class ModuleShapeRules
{
    private const string Template = "CONTRIBUTING.md › Бекенд › «Шаблон модуля»";

    private static readonly string[] ModuleFolders = ["Features", "Services", "Rules", "Models", "EventHandlers"];

    private static readonly Regex ModuleNamespace = new(
        @"^ProjectK\.BusinessLogic\.Modules\.(?<module>\w+)(\.(?<rest>.+))?$", RegexOptions.CultureInvariant);

    private static IEnumerable<(Type Type, string Module, string Tail)> ModuleTypes() =>
        SourceTree.TopLevelTypes(SourceTree.BusinessLogic)
            .Select(type => (type, match: ModuleNamespace.Match(type.Namespace ?? "")))
            .Where(pair => pair.match.Success)
            .Select(pair => (pair.type, pair.match.Groups["module"].Value, pair.match.Groups["rest"].Value));

    [Fact]
    public void Modules_ShouldHoldOnlyTheTemplateFolders()
    {
        var offenders = new List<string>();

        foreach (var module in SourceTree.Folders("ProjectK.BusinessLogic/Modules"))
        {
            var moduleName = Path.GetFileName(module);
            foreach (var folder in SourceTree.Folders(module))
            {
                var name = Path.GetFileName(folder);
                if (!ModuleFolders.Contains(name, StringComparer.Ordinal))
                {
                    offenders.Add(folder + "/");
                    continue;
                }

                // Features/<Area>/ is the only level that nests; the other folders are flat.
                var nested = name == "Features"
                    ? SourceTree.Folders(folder).SelectMany(SourceTree.Folders)
                    : SourceTree.Folders(folder);
                offenders.AddRange(nested.Select(sub => sub + "/"));
            }

            offenders.AddRange(Directory.EnumerateFiles(Path.Combine(SourceTree.BackendRoot, module), "*.cs")
                .Select(Path.GetFileName)
                .Where(file => file != moduleName + ".cs" && !Regex.IsMatch(file!, @"^\w+Errors\.cs$"))
                .Select(file => $"{module}/{file}"));
        }

        Baseline.HoldFile(
            offenders,
            "ModuleFolders",
            $"Module folders and root files off the template: only {string.Join("/, ", ModuleFolders)}/, "
            + $"and at the root <M>Module.cs and <M>Errors.cs ({Template}):");
    }

    [Fact]
    public void ModuleFolder_AndTypeEnding_ShouldAgree()
    {
        var offenders = ModuleTypes()
            .Where(entry => !Fits(entry.Type, entry.Module, entry.Tail))
            .Select(entry => $"{entry.Module}.{SourceTree.SourceName(entry.Type)}");

        Baseline.HoldFile(
            offenders,
            "ModuleRoles",
            "Module types whose folder and ending disagree: Features/<Area> holds …Command, …Query (with their "
            + "…Handler and …Validator) and …Mapping; Services/ …Service; Rules/ static …Rules; Models/ …Model; "
            + $"EventHandlers/ …EventHandler; the root <M>Module and <M>Errors ({Template}):");
    }

    private static bool Fits(Type type, string module, string rest)
    {
        var name = SourceTree.SourceName(type);
        bool Ends(params string[] suffixes) => suffixes.Any(suffix => name.EndsWith(suffix, StringComparison.Ordinal));

        return rest switch
        {
            "" => name == module || Ends("Errors"),
            "Features" => Ends("Mapping"),
            "Services" => Ends("Service"),
            "Rules" => Ends("Rules") && SourceTree.IsStatic(type),
            "Models" => Ends("Model"),
            "EventHandlers" => Ends("EventHandler"),
            _ when Regex.IsMatch(rest, @"^Features\.\w+$") =>
                Ends("Command", "Query", "CommandHandler", "QueryHandler", "Validator", "Mapping"),
            _ => false,
        };
    }

    [Fact]
    public void ModuleInsides_ShouldBeInternal()
    {
        // A request is sent by the API, and the module's door is what other modules hold; the rest is the
        // module's own kitchen, and internal makes it impossible to take from next door.
        var offenders = ModuleTypes()
            .Where(entry => entry.Type.IsPublic
                && !typeof(IBaseRequest).IsAssignableFrom(entry.Type)
                && !(entry.Tail == "" && SourceTree.SourceName(entry.Type) == entry.Module))
            .Select(entry => $"{entry.Module}.{SourceTree.SourceName(entry.Type)}");

        Baseline.HoldFile(
            offenders,
            "ModuleInternals",
            $"Public types inside a module; only requests and the <M>Module door are public, the rest is internal ({Template}):");
    }
}
