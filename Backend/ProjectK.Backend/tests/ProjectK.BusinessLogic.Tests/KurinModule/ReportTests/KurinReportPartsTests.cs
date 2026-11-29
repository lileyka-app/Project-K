using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Rules;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule.ReportTests;

/// <summary>
/// The pieces the звіт куреня is put together from: the names it gives a person, a role and a point
/// of a проба, and its header.
/// </summary>
public sealed class KurinReportPartsTests
{
    private static KurinReportSourceMemberModel Person(string first, string? middle, string last, params KurinReportPlastLevelModel[] levels) => new(
        Guid.NewGuid(), null, first, middle, last, "a@example.com", "+380500000000", new DateOnly(2010, 1, 1),
        null, null, null, PlastLevel.Entry, levels, [], [], []);

    [Fact]
    public void Initials_TakeTheFirstLetterOfEveryNameGiven()
    {
        KurinReportRosterRules.Initials(Person("іван", "петрович", "Коваль")).Should().Be("ІПК");
        KurinReportRosterRules.Initials(Person("Іван", null, "Коваль")).Should().Be("ІК");
    }

    [Fact]
    public void LatestLevelOf_PrefersTheNewestRecordedOverTheStoredField()
    {
        var member = Person("Іван", null, "Коваль",
            new KurinReportPlastLevelModel(PlastLevel.Prykhylnyk, new DateOnly(2021, 1, 1)),
            new KurinReportPlastLevelModel(PlastLevel.Uchasnyk, new DateOnly(2022, 1, 1)));

        KurinReportRosterRules.LatestLevelOf(member).Should().Be(PlastLevel.Uchasnyk);
        KurinReportRosterRules.LatestLevelOf(Person("Іван", null, "Коваль")).Should().Be(PlastLevel.Entry);
    }

    [Fact]
    public void LeadershipScopeName_NamesAGroupRoleByItsGurtok_AndAKurinRoleByNothing()
    {
        var groupKey = Guid.NewGuid();
        var names = new Dictionary<Guid, string> { [groupKey] = "Соколи" };
        var groupRole = new KurinReportSourceOfficeModel(LeadershipType.Group, null, groupKey, null, null, OfficeRole.Hurtkoviy, new DateOnly(2025, 9, 1), null);
        var kurinRole = groupRole with { Type = LeadershipType.Kurin, GroupKey = null };

        KurinReportRosterRules.LeadershipScopeName(groupRole, names).Should().Be("Соколи");
        KurinReportRosterRules.LeadershipScopeName(kurinRole, names).Should().BeNull();
        KurinReportRosterRules.LeadershipScopeName(groupRole with { Name = "Свій провід" }, names).Should().Be("Свій провід");
    }

    [Fact]
    public void ProbeTitle_GivesTheCataloguesTitle_OrTheIdWhenUnknown()
    {
        var probe = new GroupedProbeDto("p1", "Перша проба", 2, 1,
        [
            new ProbeSectionDto("s1", "Б", "Section", [new ProbePointDto("a", ""), new ProbePointDto("b", "Вузли")])
        ]);

        KurinReportRosterRules.ProbeTitle("p1", null).Should().Be("p1");
        KurinReportRosterRules.ProbeTitle("p1", probe).Should().Be("Перша проба");
    }

    [Fact]
    public void Header_NamesTheCurrentUser_AndSaysUnknownForAMissingVersion()
    {
        var userKey = Guid.NewGuid();
        var user = new Mock<ICurrentUserContext>();
        user.SetupGet(u => u.UserId).Returns(userKey);
        var users = new Dictionary<Guid, AppUser>
        {
            [userKey] = new() { Id = userKey, FirstName = "Олена", LastName = "Пчілка", Email = "o@example.com" }
        };

        var header = Header(user.Object, new ConfigurationBuilder().Build()).ReadHeader(users);

        header.GeneratedByName.Should().Be("Олена Пчілка");
        header.GeneratedByEmail.Should().Be("o@example.com");
        header.BackendVersion.Should().Be("unknown");

        var stranger = Header(Mock.Of<ICurrentUserContext>(), new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ReleaseInfo:Version"] = "v1.3" })
            .Build()).ReadHeader(users);
        stranger.GeneratedByName.Should().Be("Unknown user");
        stranger.GeneratedByEmail.Should().BeNull();
        stranger.BackendVersion.Should().Be("v1.3");
    }



    private static KurinReportDataService Header(ICurrentUserContext user, Microsoft.Extensions.Configuration.IConfiguration configuration) =>
        new(user, null!, null!, null!, Mock.Of<ProjectK.Common.Contracts.Shared.IUnitOfWork>(), null!, configuration, null!);
}
