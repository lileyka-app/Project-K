using ProjectK.Common.Dtos.DuesModule;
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

/// <summary>Every configurable field with its mode, and the край's own fields.</summary>
public sealed record KraiCardFieldsSettingsDto(
    IReadOnlyDictionary<string, string> Fields,
    IReadOnlyList<KraiCardExtraFieldDto> Extra)
{
    /// <summary>The card as it is without a profile.</summary>
    public static readonly KraiCardFieldsSettingsDto Default = new(KraiCardFieldRules.Configurable, []);

    public string ModeOf(string field)
    {
        return Fields.TryGetValue(field, out var mode) ? mode : KraiCardFieldRules.Configurable.GetValueOrDefault(field, KraiCardFieldRules.Required);
    }

    /// <summary>
    /// The fields a kurin may leave off its card, with their names: the край's optional ones and
    /// its own fields that are not required. What the край requires a kurin cannot drop.
    /// </summary>
    public IReadOnlyList<(string Key, string Label)> Hideable()
    {
        return Fields
            .Where(field => field.Value == KraiCardFieldRules.Optional)
            .Select(field => (field.Key, KraiCardFieldRules.Labels.GetValueOrDefault(field.Key, field.Key)))
            .Concat(Extra.Where(field => !field.Required).Select(field => (field.Key, field.Label)))
            .ToList();
    }

    /// <summary>The card in a kurin that hides <paramref name="hidden"/>; a key it may not hide is ignored.</summary>
    public KraiCardFieldsSettingsDto HidingFor(IReadOnlyCollection<string> hidden)
    {
        if (hidden.Count == 0)
        {
            return this;
        }

        var hideable = Hideable().Select(field => field.Key).Where(hidden.Contains).ToHashSet(StringComparer.Ordinal);
        return new KraiCardFieldsSettingsDto(
            Fields.ToDictionary(field => field.Key, field => hideable.Contains(field.Key) ? KraiCardFieldRules.Hidden : field.Value),
            Extra.Where(field => !hideable.Contains(field.Key)).ToList());
    }
}

public sealed record KraiCatalogDocumentDto
{
    /// <summary>Which краї's вмілості the kurins see, by the catalogue's own krai mark.</summary>
    /// <remarks>Проби are not set here: the three юнацькі проби are the same across Plast.</remarks>
    public IReadOnlyList<string>? BadgeSources { get; init; }

    /// <summary>Single вмілості the край leaves out of what its sources give.</summary>
    public IReadOnlyList<string>? HiddenBadges { get; init; }
}

public sealed record KraiCatalogSettingsDto(
    IReadOnlyList<string> BadgeSources,
    IReadOnlyList<string> HiddenBadges);

/// <summary>
/// One пільга of the край, such as «Брат чи сестра в курені» −20 %. A person given it pays the
/// full вкладка changed by this rule; the край's rules are copied onto each grant, so a later edit
/// here changes only what is granted after it.
/// </summary>
public sealed record KraiConcessionDocumentDto
{
    /// <summary>Stays the same when the name changes: the grants point at it.</summary>
    public string Key { get; init; } = string.Empty;

    public string Name { get; init; } = string.Empty;

    /// <summary><see cref="KraiDuesRules.Percent"/>, <see cref="KraiDuesRules.Amount"/> or <see cref="KraiDuesRules.Exempt"/>.</summary>
    public string Kind { get; init; } = KraiDuesRules.Percent;

    /// <summary>The percent taken off, or the sum taken off per quarter. Unused for an exemption.</summary>
    public decimal? Value { get; init; }

    /// <summary>Which parts of the вкладка it lowers: <see cref="KraiDuesRules.Parts"/>.</summary>
    public IReadOnlyList<string>? AppliesTo { get; init; }
}

/// <summary>A край this instance knows, with how many kurins it holds.</summary>
public sealed record KraiDto(string Code, string Name, int KurinCount);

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

/// <summary>Where the kurins of the край hand up their вкладка.</summary>
public sealed record KraiDuesSettingsDto(string Upstream)
{
    public static readonly KraiDuesSettingsDto Default = new(KraiDuesRules.Stanytsia);

    public bool PaysStanytsia => Upstream != KraiDuesRules.Krai;
    public bool PaysKrai => Upstream != KraiDuesRules.Stanytsia;

    /// <summary>The край's пільги a гурток may give, with valid rules only.</summary>
    public IReadOnlyList<DuesConcessionRuleDto> Concessions { get; init; } = [];
}

public sealed record KraiLocaleDocumentDto
{
    /// <summary>ISO 4217 code, such as UAH or CZK.</summary>
    public string? Currency { get; init; }

    /// <summary>IANA zone, such as Europe/Prague.</summary>
    public string? TimeZone { get; init; }

    /// <summary>How numbers and dates are written, such as uk-UA.</summary>
    public string? NumberLocale { get; init; }
}

public sealed record KraiLocaleSettingsDto(
    string Currency,
    string TimeZone,
    string NumberLocale);

/// <summary>
/// A край as a form offers it. <see cref="IsDefault"/> marks the край a kurin opens in when nobody
/// picks one (<c>Krai:Default</c>).
/// </summary>
public sealed record KraiNameDto(string Code, string Name, bool IsDefault);

/// <summary>
/// A край's profile as it is stored: one JSON document per revision. Every value is optional; a
/// value left out is taken from code, so an older document still reads after Lilejka grows a new
/// setting. Adding a setting means a nullable field here, its default in
/// <c>KraiProfileDirectory</c> and its place in <see cref="KraiProfileDto"/>.
/// </summary>
public sealed record KraiProfileDocumentDto
{
    public const int CurrentSchemaVersion = 1;

    public KraiCatalogDocumentDto? Catalog { get; init; }
    public KraiLocaleDocumentDto? Locale { get; init; }
    public KraiCardFieldsDocumentDto? CardFields { get; init; }
    public KraiDuesDocumentDto? Dues { get; init; }
}

/// <summary>A край's profile with every value filled in: what the rest of Lilejka reads.</summary>
public sealed record KraiProfileDto(
    string KraiCode,
    string KraiName,
    int Revision,
    KraiCatalogSettingsDto Catalog,
    KraiLocaleSettingsDto Locale,
    KraiCardFieldsSettingsDto CardFields,
    KraiDuesSettingsDto Dues);

/// <summary>
/// A край's profile for the admin editor: the stored document, not the resolved values.
/// <see cref="Revision"/> is the one in force; 0 when none was ever saved.
/// </summary>
public sealed record KraiProfileEditorDto(string KraiCode, string KraiName, int Revision, KraiProfileDocumentDto Document);

/// <summary>One saved revision of a край's profile, as the history list shows it.</summary>
public sealed record KraiProfileRevisionDto(int Revision, DateTime CreatedAtUtc, string? CreatedByName, string? Note);

/// <summary>One field a kurin may leave off its card, and whether it does.</summary>
public sealed record KurinCardFieldDto(string Key, string Label, bool Hidden);

/// <summary>
/// A край to add. <see cref="Document"/> is its first profile; left out, the край reads Ukraine's
/// вмілості and the defaults in code for the rest.
/// </summary>
public sealed record CreateKraiRequest(string Code, string Name, KraiProfileDocumentDto? Document);

/// <summary>A край's new name; its code stays.</summary>
public sealed record RenameKraiRequest(string Name);

/// <summary>A new revision: <see cref="BaseRevision"/> is the one the editor started from.</summary>
public sealed record SaveKraiProfileRequest(int BaseRevision, KraiProfileDocumentDto Document, string? Note);
