using System.Text.RegularExpressions;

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

        Baseline.HoldFile(
            offenders,
            "LongFiles",
            $"Source files longer than {MaxLines} lines; split by a narrower concept, not by technique ({Composition}):");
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

        Baseline.HoldFile(
            offenders,
            "InterfaceFiles",
            $"Module service interfaces in a file of their own; an internal I…Service sits above its one implementation ({Composition}):");
    }
}
