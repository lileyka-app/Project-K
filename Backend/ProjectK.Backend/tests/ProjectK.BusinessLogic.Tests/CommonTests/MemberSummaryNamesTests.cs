using FluentAssertions;
using ProjectK.BusinessLogic.Modules.AgendaModule.Rules;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.KurinModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Tests.CommonTests;

public class MemberSummaryNamesTests
{
    private static MemberSummaryModel Person(Guid memberKey, Guid? userKey, string first, string last)
        => new(memberKey, userKey, first, last, "person@example.com", null);

    [Fact]
    public void ByMember_NamesEachPersonOnce_ByTheFirstRowRead()
    {
        var key = Guid.NewGuid();
        var other = Guid.NewGuid();

        var names = MemberSummaryRules.ByMember(
        [
            Person(key, null, "Оксана", "Петренко"),
            Person(key, null, "Оксана", "Іваненко"),
            Person(other, Guid.NewGuid(), "", "Коваль")
        ]);

        names.Should().HaveCount(2);
        names[key].Should().Be("Оксана Петренко");
        names[other].Should().Be("Коваль");
    }

    [Fact]
    public void ByAccount_LeavesOutPeopleWithoutAnAccount_AndKeepsTheFirstRowPerAccount()
    {
        var account = Guid.NewGuid();

        var names = MemberSummaryRules.ByAccount(
        [
            Person(Guid.NewGuid(), null, "Без", "Акаунта"),
            Person(Guid.NewGuid(), account, "Оксана", "Петренко"),
            Person(Guid.NewGuid(), account, "Інша", "Людина")
        ]);

        names.Should().ContainSingle().Which.Should().Be(new KeyValuePair<Guid, string>(account, "Оксана Петренко"));
    }

    [Fact]
    public void ByAccount_KeepsAnEmptyAccountKey_WhichOnlyTheAgendaLeavesOut()
    {
        var people = new[] { Person(Guid.NewGuid(), Guid.Empty, "Оксана", "Петренко") };

        MemberSummaryRules.ByAccount(people).Should().ContainKey(Guid.Empty);
        AgendaCreatorRules.FromMembers(people).Should().BeEmpty();
    }
}
