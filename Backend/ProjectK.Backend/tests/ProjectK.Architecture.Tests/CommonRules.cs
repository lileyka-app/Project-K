using Microsoft.Extensions.Options;

namespace ProjectK.Architecture.Tests;

/// <summary>
/// The shape of <c>ProjectK.Common</c> (POL-09): kind first, then module — <c>Common/&lt;Kind&gt;/&lt;Module&gt;/</c>.
/// It is the project every other one reads, so a type in the wrong drawer there is a type everyone
/// looks for in the wrong place. The ten kinds themselves are <see cref="ProjectLayoutRules"/>.
/// </summary>
public class CommonRules
{
    private const string CommonLayout = "CONTRIBUTING.md › Бекенд › «Схема тек Common»";
    private const string WhatGoesWhere = "CONTRIBUTING.md › Бекенд › «Що куди лягає»";
    private const string DtosAndRecords = "CONTRIBUTING.md › Бекенд › «Форми даних»";

    private static readonly Regex PublicTopLevelType = new(
        @"^public\s+(?:(?:sealed|static|abstract|partial|readonly|unsafe|new)\s+)*(?:record\s+(?:class|struct)|class|record|struct|interface|enum|delegate\s+[\w<>\[\],? ]+?)\s+(?<name>\w+)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant);

    private static IEnumerable<Type> CommonTypes() => SourceTree.TopLevelTypes(SourceTree.Common);

    /// <summary>The kinds whose files gather one concept, and the word that closes such a file name.</summary>
    private static readonly (string Folder, string Plural)[] ConceptKinds =
        [("Dtos", "Dtos"), ("Models", "Models"), ("Events", "Events"), ("Enums", "Enums"), ("Contracts", "Repositories")];

    [Fact]
    public void CommonFiles_ShouldHoldOneTypeOrOneConcept()
    {
        var offenders = SourceTree.Files("ProjectK.Common")
            .Select(file => (file, names: PublicTopLevelType.Matches(SourceTree.Read(file)).Select(m => m.Groups["name"].Value).ToList()))
            .Where(pair => !NamedForItsTypes(pair.file, pair.names))
            .Select(pair => $"{pair.file} declares [{string.Join(", ", pair.names)}] — one type in the file of its name, or in Dtos/Models/Events/Enums (and repository contracts) the types of one concept in <Concept><Kind>.cs");

        Baseline.None(offenders, $"Common files that are neither one named type nor one concept ({CommonLayout}):");
    }

    private static bool NamedForItsTypes(string file, IReadOnlyList<string> names)
    {
        var fileName = Path.GetFileNameWithoutExtension(file);
        // one name: a generic type and its non-generic companion (ServiceResult<T>, ServiceResult) count as one
        if (names.All(name => name == fileName))
        {
            return true;
        }

        var segments = file.Replace('\\', '/').Split('/');
        return ConceptKinds.Any(kind => segments.Contains(kind.Folder)
            && fileName.EndsWith(kind.Plural, StringComparison.Ordinal)
            && fileName.Length > kind.Plural.Length);
    }

    [Fact]
    public void EveryOptionsType_ShouldLiveInCommonOptions()
    {
        // IConfigureOptions<T> implementations are named after what they configure, not settings themselves.
        var offenders = SourceTree.All
            .SelectMany(SourceTree.TopLevelTypes)
            .Where(type => type.Name.EndsWith("Options", StringComparison.Ordinal)
                && !type.GetInterfaces().Any(i => i.IsGenericType
                    && (i.GetGenericTypeDefinition() == typeof(IConfigureOptions<>)
                        || i.GetGenericTypeDefinition() == typeof(IPostConfigureOptions<>))))
            // Host settings that lean on ASP.NET types (ForwardedHeadersOptions) cannot live in Common.
            .Where(type => !type.Namespace!.StartsWith("ProjectK.Common.Options.", StringComparison.Ordinal)
                && type.Namespace != "ProjectK.API.Hosting")
            .Select(type => type.FullName!);

        Baseline.None(
            offenders,
            $"Options types outside Common/Options/<Module>/ (host-only settings go to API/Hosting/) ({WhatGoesWhere}):");
    }

    [Fact]
    public void Enums_ShouldHoldNoStaticClasses()
    {
        var offenders = CommonTypes()
            .Where(type => type.Namespace!.StartsWith("ProjectK.Common.Enums", StringComparison.Ordinal) && SourceTree.IsStatic(type))
            .Select(type => $"{type.FullName} — a static class describing an enum is a …Rules in Common/Rules/<Module>/");

        Baseline.None(offenders, $"Static classes among the enums ({CommonLayout}):");
    }

    [Fact]
    public void DtosAndRequests_ShouldLiveInCommonDtos()
    {
        var offenders = SourceTree.All
            .SelectMany(SourceTree.TopLevelTypes)
            .Where(type => !type.IsInterface
                && (type.Name.EndsWith("Dto", StringComparison.Ordinal) || type.Name.EndsWith("Request", StringComparison.Ordinal)))
            .Where(type => !type.Namespace!.StartsWith("ProjectK.Common.Dtos.", StringComparison.Ordinal)
                && type.Namespace != "ProjectK.API.Requests")
            .Select(type => type.FullName!);

        Baseline.None(
            offenders,
            $"Dto and Request types away from Common/Dtos; what crosses the API is a …Dto or …Request in Common/Dtos/<Module>/ "
            + $"(API/Requests/ only when it carries an IFormFile), and nothing else takes those suffixes ({DtosAndRecords}):");
    }
}
