namespace ProjectK.Architecture.Tests;

/// <summary>
/// Known debt, named one by one. A rule that reads names, folders or source text gives the same
/// answer in Debug and Release, so its baseline is held exactly: a new offender fails the rule, and so
/// does an entry that has since been fixed, until it is struck from the list. The list only gets shorter.
/// </summary>
public static class Baseline
{
    public static void Hold(IEnumerable<string> offenders, IReadOnlyCollection<string> baseline, string rule)
    {
        var found = offenders.Distinct().OrderBy(name => name, StringComparer.Ordinal).ToList();
        var added = found.Except(baseline, StringComparer.Ordinal).ToList();
        var fixedEntries = baseline.Except(found, StringComparer.Ordinal).OrderBy(name => name, StringComparer.Ordinal).ToList();

        if (added.Count > 0)
        {
            Assert.Fail(rule + SourceTree.Report(added));
        }

        if (fixedEntries.Count > 0)
        {
            Assert.Fail(
                "These baseline entries no longer break the rule; strike them from the baseline so it cannot grow back:"
                + SourceTree.Report(fixedEntries));
        }
    }

    public static void None(IEnumerable<string> offenders, string rule) => Hold(offenders, [], rule);

    /// <summary>
    /// A baseline too long to read in code (the ARCH migration lists hundreds of names), one entry per
    /// line in <c>Baselines/&lt;name&gt;.txt</c> beside this project. Held exactly, like
    /// <see cref="Hold"/>. With <c>ARCH_BASELINE_PRUNE=1</c> the file first loses the entries that are
    /// fixed — it can only shrink that way; a new offender still fails.
    /// </summary>
    public static void HoldFile(IEnumerable<string> offenders, string name, string rule)
    {
        var path = Path.Combine(SourceTree.BackendRoot, "tests", "ProjectK.Architecture.Tests", "Baselines", name + ".txt");
        var baseline = File.Exists(path)
            ? File.ReadAllLines(path).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).ToList()
            : [];
        var found = offenders.Distinct().ToList();

        if (Environment.GetEnvironmentVariable("ARCH_BASELINE_PRUNE") == "1")
        {
            var kept = baseline.Intersect(found, StringComparer.Ordinal).OrderBy(entry => entry, StringComparer.Ordinal).ToList();
            if (kept.Count != baseline.Count)
            {
                File.WriteAllLines(path, kept);
                baseline = kept;
            }
        }

        Hold(found, baseline, rule);
    }

    /// <summary>
    /// The same file, for a rule read from IL: a Release build may optimise a reference away that a
    /// Debug build keeps, so only a new offender fails; a fixed entry is struck by hand.
    /// </summary>
    public static void HoldSubsetFile(IEnumerable<string> offenders, string name, string rule)
    {
        var path = Path.Combine(SourceTree.BackendRoot, "tests", "ProjectK.Architecture.Tests", "Baselines", name + ".txt");
        var baseline = File.Exists(path)
            ? File.ReadAllLines(path).Select(line => line.Trim()).Where(line => line.Length > 0 && !line.StartsWith('#')).ToHashSet(StringComparer.Ordinal)
            : [];
        var added = offenders.Distinct().Where(entry => !baseline.Contains(entry)).OrderBy(entry => entry, StringComparer.Ordinal).ToList();
        if (added.Count > 0)
        {
            Assert.Fail(rule + SourceTree.Report(added));
        }
    }
}
