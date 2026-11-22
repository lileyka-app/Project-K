using ProjectK.Common.Rules.KraiModule;
using ProjectK.Common.Dtos.DuesModule;

namespace ProjectK.Common.Dtos.KraiModule;

/// <summary>Where the kurins of the край hand up their вкладка.</summary>
public sealed record KraiDuesSettingsDto(string Upstream)
{
    public static readonly KraiDuesSettingsDto Default = new(KraiDuesRules.Stanytsia);

    public bool PaysStanytsia => Upstream != KraiDuesRules.Krai;
    public bool PaysKrai => Upstream != KraiDuesRules.Stanytsia;

    /// <summary>The край's пільги a гурток may give, with valid rules only.</summary>
    public IReadOnlyList<DuesConcessionRuleDto> Concessions { get; init; } = [];
}
