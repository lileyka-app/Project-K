using FluentAssertions;
using Moq;
using ProjectK.BusinessLogic.Tests.TestHelpers;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.KurinModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Common.Rules.MemberModule;

namespace ProjectK.BusinessLogic.Tests.IdentityModule;

/// <summary>
/// The two decisions the scope repository used to make in SQL, now made over the facts it reads. Each
/// case is one the repository answered before, with the answer it gave.
/// </summary>
public class ResourceScopeReaderTests
{
    private static readonly Guid A = Guid.NewGuid();
    private static readonly Guid B = Guid.NewGuid();
    private static readonly Guid C = Guid.NewGuid();

    private static MembershipUladRowModel Row(MembershipKind kind, Ulad branch) => new(kind, branch);

    [Fact]
    public void ASeniorServingAsStaffInAYouthKurin_IsASenior() =>
        SeniorStandingRules.StandsInSeniorKurin(
                [Row(MembershipKind.Staff, Ulad.UPYu), Row(MembershipKind.Youth, Ulad.USP)])
            .Should().BeTrue();

    [Fact]
    public void StaffInAYouthKurinAlone_IsNoSenior() =>
        SeniorStandingRules.StandsInSeniorKurin([Row(MembershipKind.Staff, Ulad.UPYu)]).Should().BeFalse();

    [Fact]
    public void AYouthInASeniorKurin_IsASenior() =>
        SeniorStandingRules.StandsInSeniorKurin(
                [Row(MembershipKind.Youth, Ulad.USP), Row(MembershipKind.Youth, Ulad.UPS)])
            .Should().BeTrue();

    [Fact]
    public void AYouthStillInAnUpyuKurin_IsNoSenior_BesideASeniorKurin() =>
        SeniorStandingRules.StandsInSeniorKurin(
                [Row(MembershipKind.Youth, Ulad.UPYu), Row(MembershipKind.Staff, Ulad.UPS)])
            .Should().BeFalse();

    [Fact]
    public void NoOpenMembership_IsNoSenior() =>
        SeniorStandingRules.StandsInSeniorKurin([]).Should().BeFalse();

    [Fact]
    public void AMentorWithoutAnOffice_LeadsTheAssignedGroup() =>
        LedGroupRules.LedGroupKeys(new LedGroupSourcesRowModel([], [A], null)).Should().Equal(A);

    [Fact]
    public void TheOwnGroup_IsLed_WithNothingElse() =>
        LedGroupRules.LedGroupKeys(new LedGroupSourcesRowModel([], [], C)).Should().Equal(C);

    [Fact]
    public void LedGroups_AreOfficesThenAssignmentsThenTheOwnGroup_EachOnce() =>
        LedGroupRules.LedGroupKeys(new LedGroupSourcesRowModel([A, B], [B, C], A)).Should().Equal(A, B, C);

    [Fact]
    public void NothingHeld_LeadsNothing() =>
        LedGroupRules.LedGroupKeys(new LedGroupSourcesRowModel([], [], null)).Should().BeEmpty();

    [Fact]
    public async Task TheReader_AppliesTheRules_ToWhatTheRepositoryReads()
    {
        var user = Guid.NewGuid();
        var kurin = Guid.NewGuid();
        var person = Guid.NewGuid();
        var repository = new Mock<IResourceScopeRepository>();
        repository.Setup(r => r.GetLedGroupSourcesAsync(user, kurin, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LedGroupSourcesRowModel([A], [B], A));
        repository.Setup(r => r.GetOpenMembershipUladsAsync(ResourceType.BadgeProgress, person, It.IsAny<CancellationToken>()))
            .ReturnsAsync([Row(MembershipKind.Staff, Ulad.UPYu), Row(MembershipKind.Youth, Ulad.UPS)]);
        var reader = ScopeFacts.Reader(repository.Object);

        (await reader.GetLedGroupKeysAsync(user, kurin)).Should().Equal(A, B);
        (await reader.StandsInSeniorKurinAsync(ResourceType.BadgeProgress, person)).Should().BeTrue();
    }
}
