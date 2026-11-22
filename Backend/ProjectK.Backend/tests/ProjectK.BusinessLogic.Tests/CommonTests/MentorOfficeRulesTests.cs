using FluentAssertions;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;

namespace ProjectK.BusinessLogic.Tests.CommonTests;

public class MentorOfficeRulesTests
{
    private static readonly MemberOfficeModel Zvyazkovyi = new(LeadershipType.KV, LeadershipRole.Zvyazkovyi);
    private static readonly MemberOfficeModel Pysar = new(LeadershipType.Group, LeadershipRole.Pysar);

    private static MemberLookupRowModel Person(MemberOfficeModel? office, Guid? memberKey = null) =>
        new(memberKey ?? Guid.NewGuid(), Guid.NewGuid(), "Ім'я", null, "Прізвище", null, office);

    [Fact]
    public void WithAssignment_ShouldAddTheVykhovnyk_OnlyForAnAccountThatRunsAGroup()
    {
        MentorOfficeRules.WithAssignment([Pysar], runsAGroup: true).Should().Equal(Pysar, MentorOfficeRules.Office);
        MentorOfficeRules.WithAssignment([Pysar], runsAGroup: false).Should().Equal(Pysar);
    }

    [Fact]
    public void WithAssignment_ShouldNotCountTheVykhovnykTwice_ForSomeoneSeatedAsOne()
    {
        MentorOfficeRules.WithAssignment([MentorOfficeRules.Office], runsAGroup: true)
            .Should().Equal(MentorOfficeRules.Office);
    }

    [Fact]
    public void KvWithMentors_ShouldListTheSeatedFirst_ThenTheUnseatedMentorsAsVykhovnyky()
    {
        var seated = Person(Zvyazkovyi);
        var alsoMentor = Person(null, seated.MemberKey);
        var mentor = Person(null);

        var kv = MentorOfficeRules.KvWithMentors([seated], [alsoMentor, mentor, mentor]);

        kv.Should().HaveCount(2);
        kv[0].Should().Be(seated);
        kv[1].MemberKey.Should().Be(mentor.MemberKey);
        kv[1].Office.Should().Be(MentorOfficeRules.Office);
    }
}
