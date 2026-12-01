namespace ProjectK.Architecture.Tests;

/// <summary>
/// A file is the unit of reading: open it and see one concept whole, neither a splinter of it nor a heap.
/// Small things gather, big things split, and the limit is held here rather than remembered.
/// </summary>
public partial class FileRules
{
    private const string Composition = "CONTRIBUTING.md › Бекенд › «Склад файлів»";

    /// <summary>The longest a source file may grow; past it, it splits by a narrower concept.</summary>
    public const int MaxLines = 400;

    private static readonly string[] Projects = ["ProjectK.Common", "ProjectK.BusinessLogic", "ProjectK.Infrastructure", "ProjectK.API"];

    [GeneratedRegex(@"^(?:internal|public)\s+(?:(?:sealed|static|abstract|partial)\s+)*(?:class|record|struct|enum)\s", RegexOptions.Multiline)]
    private static partial Regex ConcreteType();

    [GeneratedRegex(@"^(?:internal|public)\s+(?:partial\s+)?interface\s", RegexOptions.Multiline)]
    private static partial Regex Interface();

    [Fact]
    public void Files_ShouldStayUnderTheLimit()
    {
        var offenders = Projects
            .SelectMany(SourceTree.Files)
            .Where(file => SourceTree.Read(file).Split('\n').Length > MaxLines);

        Baseline.None(
            offenders,
            $"Source files longer than {MaxLines} lines; split by a narrower concept, not by technique ({Composition}):");
    }

    /// <summary>The share of a project's files that makes a namespace one of the project's own usings.</summary>
    public const double ProjectUsingShare = 0.2;

    private static readonly string[] AllProjects =
    [
        .. Projects, "tests/ProjectK.API.Tests", "tests/ProjectK.BusinessLogic.Tests",
        "tests/ProjectK.Infrastructure.Tests", "tests/ProjectK.Architecture.Tests",
    ];

    [GeneratedRegex(@"^using ([A-Za-z_][\w.]*);\r?$", RegexOptions.Multiline)]
    private static partial Regex UsingDirective();

    [GeneratedRegex(@"<Using Include=""([^""]+)""")]
    private static partial Regex ProjectUsing();

    [GeneratedRegex(@"^\s*(?:public|internal|protected)\s+\w+\([^)]*\)\s*(?:\{(?:\s*(?:this\.)?_\w+\s*=\s*\w+;)+\s*\}|=>\s*(?:this\.)?_\w+\s*=\s*\w+;)", RegexOptions.Multiline)]
    private static partial Regex CopyingConstructor();

    [GeneratedRegex(@"^(?<indent>[ \t]*)/// <summary>\r?\n[ \t]*/// (?<text>[^<\s][^\r\n]*)\r?\n[ \t]*/// </summary>", RegexOptions.Multiline)]
    private static partial Regex ThreeLineSummary();

    [Fact]
    public void ShortSummaries_ShouldTakeOneLine()
    {
        var offenders = AllProjects
            .SelectMany(SourceTree.Files)
            .Where(file => ThreeLineSummary().Matches(SourceTree.Read(file))
                .Any(match => match.Groups["indent"].Length + "/// <summary></summary>".Length + match.Groups["text"].Value.TrimEnd().Length <= 120));

        Baseline.None(offenders, $"Three-line <summary> blocks that fit one line ({Composition}):");
    }

    [Fact]
    public void Constructors_ShouldNotOnlyCopyParameters()
    {
        var offenders = AllProjects
            .SelectMany(SourceTree.Files)
            .Where(file => CopyingConstructor().IsMatch(SourceTree.Read(file)));

        Baseline.None(offenders, $"Constructors that only copy parameters into fields; take them in a primary constructor ({Composition}):");
    }

    [Fact]
    public void Files_ShouldNotRepeatProjectUsings()
    {
        var offenders = new List<string>();
        foreach (var project in AllProjects)
        {
            var name = project.Split('/')[^1];
            var global = ProjectUsing().Matches(File.ReadAllText(Path.Combine(SourceTree.BackendRoot, project, $"{name}.csproj")))
                .Select(match => match.Groups[1].Value)
                .ToHashSet(StringComparer.Ordinal);
            var files = SourceTree.Files(project);
            var uses = files
                .SelectMany(file => UsingDirective().Matches(SourceTree.Read(file)).Select(match => (file, ns: match.Groups[1].Value)))
                .ToList();

            offenders.AddRange(uses.Where(use => global.Contains(use.ns)).Select(use => $"{use.file} repeats {use.ns}"));
            offenders.AddRange(uses
                .Where(use => !global.Contains(use.ns))
                .GroupBy(use => use.ns)
                .Where(group => group.Count() >= ProjectUsingShare * files.Count)
                .Select(group => $"{name} — {group.Key} is in {group.Count()} of {files.Count} files; add <Using Include=\"{group.Key}\" />"));
        }

        Baseline.None(offenders, $"Usings that belong to the project, not the file ({Composition}):");
    }

    [Fact]
    public void ModuleInterfaces_ShouldLiveWithTheirImplementation()
    {
        var offenders = SourceTree.Files("ProjectK.BusinessLogic/Modules")
            .Where(file => file.Contains("/Services/", StringComparison.Ordinal))
            .Where(file =>
            {
                var text = SourceTree.Read(file);
                return Interface().IsMatch(text) && !ConcreteType().IsMatch(text);
            });

        Baseline.None(
            offenders,
            $"Module service interfaces in a file of their own; an internal I…Service sits above its one implementation ({Composition}):");
    }
}
