using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.Common.Dtos.KraiModule;

public sealed record KraiCardFieldsDocumentDto
{
    /// <summary>
    /// How the card treats each of its own fields that a край may change, by name
    /// (<see cref="KraiCardFieldRules.Configurable"/>): one of <see cref="KraiCardFieldRules.Required"/>,
    /// <see cref="KraiCardFieldRules.Optional"/> or <see cref="KraiCardFieldRules.Hidden"/>.
    /// </summary>
    public IReadOnlyDictionary<string, string>? Fields { get; init; }

    /// <summary>Fields of the край's own that the card does not have, such as a visa type.</summary>
    public IReadOnlyList<KraiCardExtraFieldDto>? Extra { get; init; }
}
