using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Modules.DuesModule.Models;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Models.MemberModule;

namespace ProjectK.BusinessLogic.Tests.DuesModule;

/// <summary>Someone who left the kurin with a debt is still named in its dues, but not offered in its pickers.</summary>
public class DuesNamesTests
{
    private static readonly Guid Kurin = Guid.NewGuid();
    private static readonly Guid Group = Guid.NewGuid();

    private static readonly KurinMembershipModel Staying =
        new(Guid.NewGuid(), Guid.NewGuid(), Group, MembershipKind.Youth, new DateTime(2025, 9, 1), null);

    private static readonly KurinMembershipModel Left =
        new(Guid.NewGuid(), Guid.NewGuid(), Group, MembershipKind.Youth, new DateTime(2024, 9, 1), new DateTime(2026, 6, 1));

    private readonly Mock<IMemberModule> _members = new();

    private Task<DuesNamesModel> Load()
    {
        var memberships = new Mock<IKurinModule>();
        memberships.Setup(m => m.GetInKurinAsync(Kurin, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Staying, Left]);
        memberships.Setup(m => m.GetMembersInKurinAsync(Kurin, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new KurinMemberModel(Person(Staying.MemberKey, "Остап", "Бондаренко"), Kurin, null)]);
        return DuesReads.Over(Mock.Of<IUnitOfWork>(), memberships.Object, _members.Object).NamesAsync(Kurin, CancellationToken.None);
    }

    private static MemberSummaryModel Person(Guid memberKey, string first, string last) =>
        new(memberKey, Guid.NewGuid(), first, last, $"{memberKey}@example.org", null);

    [Fact]
    public async Task Names_someone_who_left_from_their_member_record()
    {
        _members.Setup(m => m.GetByKeysAsync(
                It.Is<IReadOnlyCollection<Guid>>(keys => keys.Count == 1 && keys.Contains(Left.MemberKey)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync([Person(Left.MemberKey, "Андрій", "Мельник")]);

        var names = await Load();

        names.OfMembership(Left.MembershipKey).Should().Be("Андрій Мельник");
        names.OfMembership(Staying.MembershipKey).Should().Be("Остап Бондаренко");
    }

    [Fact]
    public async Task Offers_only_those_who_stand_in_the_kurin_now()
    {
        _members.Setup(m => m.GetByKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([Person(Left.MemberKey, "Андрій", "Мельник")]);

        var names = await Load();

        names.Members.Select(p => p.MemberKey).Should().Equal(Staying.MemberKey);
    }

    [Fact]
    public async Task Says_a_dash_for_a_member_record_that_is_gone()
    {
        _members.Setup(m => m.GetByKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        var names = await Load();

        names.OfMembership(Left.MembershipKey).Should().Be("—");
    }
}
