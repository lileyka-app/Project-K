using ProjectK.Common.Rules.KraiModule;

namespace ProjectK.Common.Dtos.KraiModule;

/// <summary>A field a край adds to the card. Its value is kept on the member under <see cref="Key"/>.</summary>
public sealed record KraiCardExtraFieldDto
{
    public string Key { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;

    /// <summary><see cref="KraiCardFieldRules.Text"/> or <see cref="KraiCardFieldRules.Date"/>.</summary>
    public string Type { get; init; } = KraiCardFieldRules.Text;

    public bool Required { get; init; }
}
