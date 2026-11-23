using FluentAssertions;
using ProjectK.BusinessLogic.Modules.KraiModule.Rules;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.BusinessLogic.Tests.KraiModule;

public class KraiConcessionProfileTests
{
    private static KraiProfileDocumentDto With(params KraiConcessionDocumentDto[] concessions) =>
        KraiProfileJsonRules.Normalize(new KraiProfileDocumentDto { Dues = new KraiDuesDocumentDto { Concessions = concessions } });

    [Fact]
    public void Normalizing_TrimsAndLowersTheRule_AndDropsTheValueOfAnExemption()
    {
        var document = With(new KraiConcessionDocumentDto
        {
            Key = " free ",
            Name = " Звільнення ",
            Kind = " EXEMPT ",
            Value = 5,
            AppliesTo = [" Group ", "group", ""]
        });

        var concession = document.Dues!.Concessions!.Single();
        concession.Key.Should().Be("free");
        concession.Name.Should().Be("Звільнення");
        concession.Kind.Should().Be(KraiDuesRules.Exempt);
        concession.Value.Should().BeNull();
        concession.AppliesTo.Should().Equal("group");
        KraiProfileJsonRules.Validate(document).Should().BeEmpty();
    }

    [Fact]
    public void AGoodRule_SurvivesTheRoundTrip()
    {
        var document = With(new KraiConcessionDocumentDto { Key = "sibling", Name = "Брат", Kind = "percent", Value = 20, AppliesTo = ["stanytsia"] });

        var json = KraiProfileJsonRules.Serialize(document);

        KraiProfileJsonRules.Parse(json).Dues!.Concessions!.Single().Value.Should().Be(20);
        json.Should().Contain("\"concessions\"");
    }

    [Fact]
    public void BadRules_AreExplained()
    {
        var errors = KraiProfileJsonRules.Validate(With(
            new KraiConcessionDocumentDto { Key = "Bad Key", Name = "", Kind = "percent", Value = 0, AppliesTo = [] },
            new KraiConcessionDocumentDto { Key = "dup", Name = "Одна", Kind = "amount", Value = -5, AppliesTo = ["moon"] },
            new KraiConcessionDocumentDto { Key = "dup", Name = "Друга", Kind = "gift", AppliesTo = ["kurin"] }));

        errors.Should().Contain(e => e.Contains("share the key 'dup'"));
        errors.Should().Contain(e => e.Contains("latin letters, digits and hyphens"));
        errors.Should().Contain(e => e.Contains("name of 1 to 80"));
        errors.Should().Contain(e => e.Contains("at most 100 percent"));
        errors.Should().Contain(e => e.Contains("at least one part"));
        errors.Should().Contain(e => e.Contains("more than zero"));
        errors.Should().Contain(e => e.Contains("'moon'"));
        errors.Should().Contain(e => e.Contains("'gift'"));
    }
}
