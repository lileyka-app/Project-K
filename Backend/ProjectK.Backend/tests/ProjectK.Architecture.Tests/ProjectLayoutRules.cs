using ProjectK.Common.Models.Shared;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// ARCH level 2: the top folders of each project, and the ten kinds of <c>Common</c>. A folder says what
/// is in it; Infrastructure had nine of them for three ideas (the database, the outside world, the
/// background jobs), and the API twelve.
/// </summary>
public class ProjectLayoutRules
{
    private const string WhatGoesWhere = "CONTRIBUTING.md › Бекенд › «Що куди лягає»";
    private const string CommonLayout = "CONTRIBUTING.md › Бекенд › «Схема тек Common»";

    private static readonly string[] CommonKinds =
        ["Entities", "Enums", "Dtos", "Models", "Contracts", "Events", "Rules", "Options", "Exceptions", "Extensions"];

    /// <summary>Project folders that hold no hand-written code a rule could place.</summary>
    private static readonly string[] ToolingFolders = ["Properties"];

    public static TheoryData<string, string[], string[]> Projects() => new()
    {
        { "ProjectK.BusinessLogic", ["Modules", "Shared", "Behaviors"], ["DependencyInjection.cs"] },
        { "ProjectK.Infrastructure", ["Persistence", "Integrations", "BackgroundServices"], ["DependencyInjection.cs"] },
        { "ProjectK.API", ["Controllers", "Hosting", "Middleware", "Filters", "Security", "Requests", "Extensions"], ["Program.cs"] },
        { "ProjectK.Common", CommonKinds, [] },
    };

    [Theory]
    [MemberData(nameof(Projects))]
    public void Project_ShouldHoldOnlyItsTopFolders(string project, string[] folders, string[] rootFiles)
    {
        var offenders = SourceTree.Folders(project)
            .Where(folder => !folders.Contains(Path.GetFileName(folder), StringComparer.Ordinal)
                && !ToolingFolders.Contains(Path.GetFileName(folder), StringComparer.Ordinal))
            .Select(folder => folder + "/")
            .Concat(Directory.EnumerateFiles(Path.Combine(SourceTree.BackendRoot, project), "*.cs")
                .Select(Path.GetFileName)
                .Where(file => file != "GlobalSuppressions.cs" && !rootFiles.Contains(file, StringComparer.Ordinal))
                .Select(file => $"{project}/{file}"));

        Baseline.HoldFile(
            offenders,
            "ProjectFolders." + project,
            $"{project} outside its top folders ({string.Join(", ", folders)}) ({WhatGoesWhere}):");
    }

    [Fact]
    public void Common_ShouldHaveOnlyTheTenKinds()
    {
        var offenders = SourceTree.TopLevelTypes(SourceTree.Common)
            .Where(type => !CommonKinds.Any(kind => type.Namespace == $"ProjectK.Common.{kind}"
                || type.Namespace!.StartsWith($"ProjectK.Common.{kind}.", StringComparison.Ordinal)))
            .Select(SourceTree.SourceNameWithNamespace);

        Baseline.HoldFile(
            offenders,
            "CommonKinds",
            $"Common types outside the ten kinds ({string.Join(", ", CommonKinds)}); Records/ became Models/ ({CommonLayout}):");
    }

    [Fact]
    public void CommonKinds_ShouldHoldWhatTheirNameSays()
    {
        var offenders = SourceTree.TopLevelTypes(SourceTree.Common)
            .Where(type => !Holds(type))
            .Select(SourceTree.SourceName);

        Baseline.HoldFile(
            offenders,
            "CommonKindRoles",
            "Common types in the wrong kind: Contracts/ holds interfaces only, Models/ …Model, Exceptions/ …Exception, "
            + $"Extensions/ static …Extensions, Rules/ static …Rules, Dtos/ …Dto or …Request ({CommonLayout}):");
    }

    private static bool Holds(Type type)
    {
        var name = SourceTree.SourceName(type);
        bool In(string kind) => type.Namespace!.StartsWith($"ProjectK.Common.{kind}", StringComparison.Ordinal);

        if (In("Contracts"))
        {
            return type.IsInterface;
        }

        if (In("Models"))
        {
            return name.EndsWith("Model", StringComparison.Ordinal) || name == "ServiceResult";
        }

        if (In("Exceptions"))
        {
            return name.EndsWith("Exception", StringComparison.Ordinal);
        }

        if (In("Extensions"))
        {
            return SourceTree.IsStatic(type) && name.EndsWith("Extensions", StringComparison.Ordinal);
        }

        if (In("Rules"))
        {
            return SourceTree.IsStatic(type) && name.EndsWith("Rules", StringComparison.Ordinal);
        }

        if (In("Dtos"))
        {
            return name.EndsWith("Dto", StringComparison.Ordinal) || name.EndsWith("Request", StringComparison.Ordinal);
        }

        return true;
    }
}
