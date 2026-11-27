using FluentAssertions;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.MembershipTransfer;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Rules.KurinModule;

namespace ProjectK.BusinessLogic.Tests.KurinModule.HandlerTests.MembershipHandlers;

/// <summary>
/// A senior kurin asking for someone must not read as the УПЮ kurin of the same number: «5-й курінь
/// УСП», not «к. ч. 5».
/// </summary>
public class TransferKurinNamesTests
{
    [Fact]
    public void ASeniorKurin_IsNamedByItsGilky_AndAYouthKurinByItsNumber()
    {
        KurinUladRules.InText(new Kurin(5, Ulad.USP)).Should().Be("5-й курінь УСП");
        KurinUladRules.InText(Kurin.InUlads([new(Ulad.USP, 5), new(Ulad.UPS, 20)]))
            .Should().Be("5-й курінь УСП · 20-й курінь УПС");
        KurinUladRules.InText(new Kurin(5)).Should().Be("к. ч. 5");
        KurinUladRules.InText(new Kurin(null)).Should().Be("підг. курінь");
    }

    [Fact]
    public void ARequestsKurin_CarriesItsGilky()
    {
        var senior = new Kurin(5, Ulad.USP);

        var named = senior.ToRequestKurinDto(senior.KurinKey);

        named.Number.Should().Be(5);
        named.Branches.Should().Equal(new KurinNumberingDto(Ulad.USP, 5));
        MembershipTransferMapping.ToRequestKurinDto(null, Guid.NewGuid()).Branches.Should().BeEmpty();
    }
}
