using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using ProjectK.Common.Extensions;

namespace ProjectK.API.Tests.Security;

/// <summary>
/// Freezes what <see cref="RolePermissionRules.Resolve(IEnumerable{string})"/> grants each role under the
/// default kurin policy, so a refactor of the map cannot move a right without someone saying so.
/// The frozen output lives in <c>RolePermissionRules.golden.json</c> next to this file; a deliberate change is declared in
/// <see cref="IntendedChanges"/> with its reason instead of rewriting the fixture.
/// Regenerate the fixture on purpose (and empty <see cref="IntendedChanges"/>) with
/// <c>PROJECTK_REGENERATE_PERMISSION_GOLDEN=1 dotnet test --filter RolePermissionRulesGoldenTests</c>.
/// </summary>
public class RolePermissionRulesGoldenTests
{
    private const string FixtureName = "RolePermissionRules.golden.json";
    private const string RegenerateVariable = "PROJECTK_REGENERATE_PERMISSION_GOLDEN";

    private static readonly JsonSerializerOptions FixtureJson = new() { WriteIndented = true, NewLine = "\n" };

    // Declared before IntendedChanges: static fields initialise in textual order.
    private static readonly string[] KurinOffices =
        ["Kurin.Kurinnuy", "Kurin.Gospodar", "Kurin.Horunjiy", "Kurin.Hronikar", "Kurin.OtherKurin", "Kurin.Pysar", "Kurin.Skarbnyk", "Kurin.Suddya"];

    private static readonly string[] GroupOffices =
        ["Group.Hurtkoviy", "Group.Gospodar", "Group.Horunjiy", "Group.Hronikar", "Group.OtherGroup", "Group.Pysar", "Group.Skarbnyk", "Group.Suddya"];

    /// <summary>
    /// Every difference from the fixture that is meant. <c>Roles</c> null means every role the fixture
    /// lists; a removal there drops the permission wherever it was granted.
    /// </summary>
    private static readonly IntendedChange[] IntendedChanges =
    [
        new(ChangeKind.Removed, "MemberAward:Update:Own",
            "Dead grant: reviewing one's own award was only stopped by RequireGroupLeadership."),
        new(ChangeKind.Removed, "BadgeProgress:Update:Own",
            "Dead grant: reviewing one's own badge was only stopped by RequireGroupLeadership."),

        new(ChangeKind.Added, "MemberContacts:Read:KurinWide",
            "Contacts became their own resource; by default the КВ and the kurin's провід see them kurin-wide.",
            [Zvyazkovyi, Vykhovnyk, Instruktor, SystemRoleRules.Admin, .. KurinOffices]),
        new(ChangeKind.Added, "MemberContacts:Read:OwnGroups",
            "Closed default (owner, 2026-10-23): a гурток's провід and youth see contacts only in their own гурток.",
            [SystemRoleRules.Member, .. GroupOffices]),
        new(ChangeKind.Added, "MemberBirthDate:Read:KurinWide",
            "Closed default (owner, 2026-10-23): the full birth date with the year is for the КВ only.",
            [Zvyazkovyi, Vykhovnyk, Instruktor, SystemRoleRules.Admin]),
        new(ChangeKind.Added, "MemberBirthday:Read:KurinWide",
            "The birthday became its own resource; by default everyone still sees it kurin-wide."),
        .. PrivateDataReads("MemberAddress"),
        .. PrivateDataReads("MemberParents"),
        .. PrivateDataReads("MemberExtras"),
        new(ChangeKind.Added, "KurinJournal:Read:KurinWide",
            "New Журнал дій; the whole КВ reads it by default.",
            [Zvyazkovyi, Vykhovnyk, Instruktor, SystemRoleRules.Admin]),
        new(ChangeKind.Added, "GroupProbeEdition:Update:KurinWide",
            "New right ChooseProbeEdition (PROBE-06): by default the Звʼязковий switches a гурток's edition.",
            [Zvyazkovyi, SystemRoleRules.Admin]),
        new(ChangeKind.Added, "GroupProbeEdition:Read:KurinWide",
            "A new resource gets the general kurin-wide read every resource has; nothing asks for it yet."),
        .. new[] { "Create", "Delete", "Manage" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"GroupProbeEdition:{action}:KurinWide",
            "The administrator holds every action on every resource.",
            [SystemRoleRules.Admin])),
        new(ChangeKind.Added, "ProbeProgress:Delete:OwnGroups",
            "Unsigning a probe became its own right (UnsignProbe); the впорядник keeps it for his гурток.",
            [Vykhovnyk, Instruktor]),
        new(ChangeKind.Removed, "AgendaItem:Create:KurinWide",
            "Whom an item is assigned to became the kurin's policy (Assign*); an інструктор and a гурток's провід reach their own гурток by default, a впорядник the whole kurin.",
            [Instruktor, .. GroupOffices]),
        new(ChangeKind.Added, "AgendaItem:Create:OwnGroups",
            "Whom an item is assigned to became the kurin's policy (Assign*); an інструктор and a гурток's провід reach their own гурток by default, a впорядник the whole kurin.",
            [Instruktor, .. GroupOffices]),
        .. AdminCoversTheNewResources(),
        .. new[] { "Create", "Delete", "Manage" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"MemberTag:{action}:KurinWide",
            "New resource MemberTag (TAG-01); the admin holds every action on every resource.",
            [SystemRoleRules.Admin])),
        new(ChangeKind.Added, "MemberTag:Read:KurinWide",
            "New right SeeTags (TAG-01): by default the КВ and the kurin's провід see everyone's tags.",
            [Zvyazkovyi, Vykhovnyk, Instruktor, SystemRoleRules.Admin, .. KurinOffices]),
        new(ChangeKind.Added, "MemberTag:Read:OwnGroups",
            "New right SeeTags (TAG-01): by default a гурток's провід sees the tags in its own гурток.",
            [.. GroupOffices]),
        new(ChangeKind.Added, "MemberTag:Update:KurinWide",
            "New right ManageTags (TAG-01): by default the Звʼязковий defines tags and puts them on people.",
            [Zvyazkovyi, SystemRoleRules.Admin]),
        new(ChangeKind.Added, "KurinSettings:Read:KurinWide",
            "ACCESS-04 (owner, 2026-10-30): the whole КВ reads the kurin's settings; only the Звʼязковий changes them.",
            [Zvyazkovyi, Vykhovnyk, Instruktor, SystemRoleRules.Admin]),
        .. new[] { "Create", "Update", "Delete", "Manage" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"KurinSettings:{action}:KurinWide",
            "The administrator holds every action on every resource.",
            [SystemRoleRules.Admin])),
        .. new[] { "Read", "Update" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"KurinArchive:{action}:KurinWide",
            "ARCH-01 (owner, 2026-10-30): the Звʼязковий reads and corrects the kurin's whole archive.",
            [Zvyazkovyi, SystemRoleRules.Admin])),
        new(ChangeKind.Added, "KurinArchive:Delete:KurinWide",
            "ARCH-01 (owner, 2026-11-01): only the Звʼязковий deletes from the archive, in the danger zone.",
            [Zvyazkovyi, SystemRoleRules.Admin]),
        .. new[] { "Read", "Update" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"KurinArchive:{action}:OwnGroups",
            "ARCH-01 (owner, 2026-10-30): a гурток's провід corrects its own гурток's archive.",
            ["Group.Hurtkoviy", Vykhovnyk, Instruktor])),
        .. new[] { "Create", "Manage" }.Select(action => new IntendedChange(
            ChangeKind.Added, $"KurinArchive:{action}:KurinWide",
            "The administrator holds every action on every resource.",
            [SystemRoleRules.Admin]))
    ];

    private const string Zvyazkovyi = "KV.Zvyazkovyi";
    private const string Vykhovnyk = "KV.Vykhovnyk";
    private const string Instruktor = "KV.Instruktor";

    // Address, parents and the край's extra fields were scrubbed in the card for anyone but the
    // Звʼязковий and the гурток's впорядник; now that is a permission, at the same reach.
    private static IEnumerable<IntendedChange> PrivateDataReads(string resource) =>
    [
        new(ChangeKind.Added, $"{resource}:Read:KurinWide",
            "Private card data became its own resource; the Звʼязковий still sees it kurin-wide.",
            [Zvyazkovyi, SystemRoleRules.Admin]),
        new(ChangeKind.Added, $"{resource}:Read:OwnGroups",
            "Private card data became its own resource; the впорядник still sees it for his гурток.",
            [Vykhovnyk, Instruktor])
    ];

    private static IEnumerable<IntendedChange> AdminCoversTheNewResources() =>
        new[] { "MemberContacts", "MemberBirthDate", "MemberBirthday", "MemberAddress", "MemberParents", "MemberExtras", "KurinJournal" }
            .SelectMany(resource => new[] { "Create", "Update", "Delete", "Manage" }
                .Select(action => new IntendedChange(ChangeKind.Added, $"{resource}:{action}:KurinWide",
                    "The admin holds every action on every resource, the new ones included.",
                    [SystemRoleRules.Admin])));

    [Fact]
    public void Resolve_MatchesTheFrozenMap_PlusIntendedChanges()
    {
        var actual = CurrentMap();

        if (Environment.GetEnvironmentVariable(RegenerateVariable) == "1")
        {
            File.WriteAllText(FixturePath(), JsonSerializer.Serialize(actual, FixtureJson) + "\n");
            return;
        }

        var frozen = ReadFixture();
        var expected = Apply(frozen, IntendedChanges, out var staleChanges);

        var report = new StringBuilder();
        foreach (var stale in staleChanges)
        {
            report.AppendLine(CultureInfo.InvariantCulture, $"Intended change no longer differs from the fixture: {stale}");
        }

        foreach (var role in expected.Keys.Union(actual.Keys).Order(StringComparer.Ordinal))
        {
            var want = expected.TryGetValue(role, out var e) ? e : [];
            var got = actual.TryGetValue(role, out var a) ? a : [];
            var missing = want.Except(got).Order(StringComparer.Ordinal).ToList();
            var extra = got.Except(want).Order(StringComparer.Ordinal).ToList();
            if (missing.Count == 0 && extra.Count == 0)
            {
                continue;
            }

            report.AppendLine(role);
            missing.ForEach(permission => report.AppendLine(CultureInfo.InvariantCulture, $"  - {permission}"));
            extra.ForEach(permission => report.AppendLine(CultureInfo.InvariantCulture, $"  + {permission}"));
        }

        Assert.True(
            report.Length == 0,
            "RolePermissionRules drifted from the frozen map (- lost, + gained). Declare a meant change in " +
            $"IntendedChanges, or regenerate with {RegenerateVariable}=1.\n{report}");
    }

    private static SortedDictionary<string, List<string>> CurrentMap()
    {
        var roles = LeadershipOfficeRules.All()
            .Select(office => SystemRoleRules.ForOffice(office.Type, office.Role))
            .Append(SystemRoleRules.Member)
            .Append(SystemRoleRules.Admin);

        var map = new SortedDictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (var role in roles)
        {
            map[role] = RolePermissionRules.Resolve([role])
                .Select(permission => permission.ToClaimValue())
                .Order(StringComparer.Ordinal)
                .ToList();
        }

        return map;
    }

    private static Dictionary<string, HashSet<string>> Apply(
        IReadOnlyDictionary<string, List<string>> frozen,
        IEnumerable<IntendedChange> changes,
        out List<IntendedChange> stale)
    {
        var expected = frozen.ToDictionary(pair => pair.Key, pair => pair.Value.ToHashSet(StringComparer.Ordinal));
        stale = [];

        foreach (var change in changes)
        {
            var applied = false;
            foreach (var role in change.Roles ?? expected.Keys.ToArray())
            {
                if (!expected.TryGetValue(role, out var permissions))
                {
                    permissions = new HashSet<string>(StringComparer.Ordinal);
                    expected[role] = permissions;
                }

                applied |= change.Kind == ChangeKind.Removed
                    ? permissions.Remove(change.Permission)
                    : permissions.Add(change.Permission);
            }

            if (!applied)
            {
                stale.Add(change);
            }
        }

        return expected;
    }

    private static Dictionary<string, List<string>> ReadFixture()
    {
        using var stream = typeof(RolePermissionRulesGoldenTests).Assembly
            .GetManifestResourceStream($"{typeof(RolePermissionRulesGoldenTests).Namespace}.{FixtureName}")
            ?? throw new InvalidOperationException($"{FixtureName} is not embedded in the test assembly.");

        return JsonSerializer.Deserialize<Dictionary<string, List<string>>>(stream)
            ?? throw new InvalidOperationException($"{FixtureName} is empty.");
    }

    private static string FixturePath([CallerFilePath] string testFile = "") =>
        Path.Combine(Path.GetDirectoryName(testFile)!, FixtureName);

    private enum ChangeKind
    {
        Added,
        Removed
    }

    private sealed record IntendedChange(ChangeKind Kind, string Permission, string Reason, string[]? Roles = null)
    {
        public override string ToString() =>
            $"{Kind} {Permission} for {(Roles is null ? "every role" : string.Join(", ", Roles))} ({Reason})";
    }
}
