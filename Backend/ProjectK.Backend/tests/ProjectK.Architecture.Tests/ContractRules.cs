namespace ProjectK.Architecture.Tests;

/// <summary>
/// ARCH level 1: two ways between modules and one way to the database. A module answers others
/// through one <c>I&lt;M&gt;Module</c>; everything "after" goes by events. Six mechanisms had grown —
/// directories, writers, duty sources, catalogs, single-purpose contracts, module unit-of-work facades —
/// each invented for one case.
/// </summary>
public class ContractRules
{
    private const string Boundaries = "CONTRIBUTING.md › Бекенд › «Межі модулів»";

    [Fact]
    public void ModuleContracts_ShouldBeTheModuleDoorARepositoryOrAService()
    {
        var offenders = SourceTree.TopLevelTypes(SourceTree.Common)
            .Where(type => type.IsInterface
                && type.Namespace!.StartsWith("ProjectK.Common.Contracts.", StringComparison.Ordinal)
                && type.Namespace != "ProjectK.Common.Contracts.Shared")
            .Where(type =>
            {
                var module = type.Namespace!["ProjectK.Common.Contracts.".Length..];
                var name = SourceTree.SourceName(type);
                return name != "I" + module
                    && !name.EndsWith("Repository", StringComparison.Ordinal)
                    && !name.EndsWith("Service", StringComparison.Ordinal);
            })
            .Select(SourceTree.SourceName);

        Baseline.HoldFile(
            offenders,
            "ModuleContracts",
            "Contracts in Common/Contracts/<M>/ other than the module's door I<M>Module, a repository or an outside "
            + $"service; questions and synchronous writes to a module go through its I<M>Module ({Boundaries}):");
    }

    [Fact]
    public void Database_ShouldBeReachedThroughOneUnitOfWork()
    {
        var offenders = SourceTree.TopLevelTypes(SourceTree.Common)
            .Where(type => type.IsInterface
                && SourceTree.SourceName(type).EndsWith("UnitOfWork", StringComparison.Ordinal)
                && SourceTree.SourceName(type) != "IUnitOfWork")
            .Select(SourceTree.SourceName);

        Baseline.HoldFile(
            offenders,
            "UnitOfWorkFacades",
            $"Unit-of-work facades beside IUnitOfWork; every repository sits in the one IUnitOfWork, and the module boundary test keeps the tables apart ({Boundaries}):");
    }
}
