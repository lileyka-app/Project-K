using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.Common.Dtos.KraiModule;

public sealed record KraiDuesDocumentDto
{
    /// <summary>
    /// Where the kurins hand up the вкладка: <see cref="KraiDuesRules.Stanytsia"/>,
    /// <see cref="KraiDuesRules.Krai"/> or <see cref="KraiDuesRules.Both"/>.
    /// </summary>
    public string? Upstream { get; init; }

    /// <summary>The край's own пільги and знижки, which a гурток gives a person on top of the kurin's пільга.</summary>
    public IReadOnlyList<KraiConcessionDocumentDto>? Concessions { get; init; }
}
