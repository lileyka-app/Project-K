using System.Text.Json;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Modules.KraiModule.Rules;
using ProjectK.BusinessLogic.Shared.Rules;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.DuesModule;
using ProjectK.Common.Dtos.KraiModule;
using ProjectK.Common.Entities.KraiModule;
using ProjectK.Common.Enums.DuesModule;
using ProjectK.Common.Rules.AgendaModule;
using ProjectK.Common.Rules.KraiModule;
using ProjectK.Common.Rules.Shared;

namespace ProjectK.BusinessLogic.Modules.KraiModule.Services;

/// <summary>
/// Builds a край's profile: the values in code first, the край's latest saved revision over them.
/// The values in code are how Lilejka worked before profiles, so an empty profile changes nothing.
/// </summary>
internal sealed class KraiProfileService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IBackendCacheService _cache;
    private readonly ILogger<KraiProfileService> _logger;

    public KraiProfileService(IUnitOfWork unitOfWork, IBackendCacheService cache, ILogger<KraiProfileService> logger)
    {
        _unitOfWork = unitOfWork;
        _cache = cache;
        _logger = logger;
    }

    public Task<KraiProfileDto?> GetForKraiAsync(string kraiCode, CancellationToken cancellationToken = default)
    {
        return _cache.GetOrCreateAsync(
            BackendCacheRules.KraiProfileReads,
            kraiCode,
            token => BuildAsync(kraiCode, token),
            cancellationToken);
    }

    public async Task<KraiProfileDto?> GetForKurinAsync(Guid kurinKey, CancellationToken cancellationToken = default)
    {
        var kurin = await _unitOfWork.Kurins.GetByKeyAsync(kurinKey, cancellationToken);
        if (kurin is null || await GetForKraiAsync(kurin.KraiCode, cancellationToken) is not { } profile)
        {
            return null;
        }

        // The край's profile is shared and cached; what the kurin leaves off its card is its own.
        var hidden = KurinHiddenCardFieldRules.Read(kurin.HiddenCardFields);
        return hidden.Count == 0 ? profile : profile with { CardFields = profile.CardFields.HidingFor(hidden) };
    }

    private async Task<KraiProfileDto?> BuildAsync(string kraiCode, CancellationToken cancellationToken)
    {
        var krai = await _unitOfWork.Krais.GetAsync(kraiCode, cancellationToken);
        if (krai is null)
        {
            return null;
        }

        var revision = await _unitOfWork.Krais.GetLatestProfileRevisionAsync(kraiCode, cancellationToken);
        return Resolve(krai, revision, Read(revision));
    }

    private KraiProfileDocumentDto Read(KraiProfileRevision? revision)
    {
        if (revision is null)
        {
            return new KraiProfileDocumentDto();
        }

        // A revision newer than this Lilejka understands is still read: fields it does not know
        // are skipped, the ones it knows keep their meaning. A schema change that renames or
        // reinterprets a field adds its conversion here, keyed on SchemaVersion.
        try
        {
            return KraiProfileJsonRules.Parse(revision.Json);
        }
        catch (JsonException exception)
        {
            // A broken profile must not take the kurins of its край down with it; they work on
            // the values in code until an admin saves a good one.
            _logger.LogError(exception, "Profile revision {Revision} of край {Krai} is not valid JSON; using the defaults.", revision.Revision, revision.KraiCode);
            return new KraiProfileDocumentDto();
        }
    }

    private static KraiProfileDto Resolve(Krai krai, KraiProfileRevision? revision, KraiProfileDocumentDto document)
    {
        var catalog = document.Catalog;
        var locale = document.Locale;

        return new KraiProfileDto(
            krai.Code,
            krai.Name,
            revision?.Revision ?? 0,
            new KraiCatalogSettingsDto(
                BadgeSources: Codes(catalog?.BadgeSources) ?? [krai.Code],
                HiddenBadges: Ids(catalog?.HiddenBadges)),
            new KraiLocaleSettingsDto(
                Currency: TextRules.TrimOrNull(locale?.Currency)?.ToUpperInvariant() ?? "UAH",
                TimeZone: TextRules.TrimOrNull(locale?.TimeZone) ?? AgendaRecurrenceRules.DefaultZone.Id,
                NumberLocale: TextRules.TrimOrNull(locale?.NumberLocale) ?? "uk-UA"),
            CardFields(document.CardFields),
            new KraiDuesSettingsDto(TextRules.TrimOrNull(document.Dues?.Upstream)?.ToLowerInvariant() is { } upstream && KraiDuesRules.Upstreams.Contains(upstream)
                ? upstream
                : KraiDuesRules.Stanytsia)
            {
                Concessions = Concessions(document.Dues?.Concessions)
            });
    }

    // Only a rule this Lilejka can work out is offered; a broken one is left out, not guessed at.
    private static IReadOnlyList<DuesConcessionRuleDto> Concessions(IReadOnlyList<KraiConcessionDocumentDto>? concessions)
    {
        return (concessions ?? [])
            .Select(c => new DuesConcessionRuleDto(
                TextRules.TrimOrNull(c.Key) ?? string.Empty,
                TextRules.TrimOrNull(c.Name) ?? string.Empty,
                TextRules.TrimOrNull(c.Kind)?.ToLowerInvariant() ?? string.Empty,
                c.Value ?? 0,
                DuesConcessionRuleDto.PartsOf(c.AppliesTo)))
            .Where(rule => rule.Key.Length > 0
                && rule.Name.Length > 0
                && rule.Parts != DuesParts.None
                && rule.Kind switch
                {
                    KraiDuesRules.Exempt => true,
                    KraiDuesRules.Percent => rule.Value is > 0 and <= 100,
                    KraiDuesRules.Amount => rule.Value > 0,
                    _ => false
                })
            .DistinctBy(rule => rule.Key)
            .ToList();
    }

    // The card as it was before profiles, with whatever the край changed over it. A mode or a
    // field this Lilejka does not know is left out rather than guessed at.
    private static KraiCardFieldsSettingsDto CardFields(KraiCardFieldsDocumentDto? document)
    {
        var fields = KraiCardFieldRules.Configurable.ToDictionary(
            field => field.Key,
            field => document?.Fields is { } set
                && set.TryGetValue(field.Key, out var mode)
                && KraiCardFieldRules.Modes.Contains(mode)
                    ? mode
                    : field.Value);

        var extra = (document?.Extra ?? [])
            .Where(field => !string.IsNullOrWhiteSpace(field.Key)
                && !string.IsNullOrWhiteSpace(field.Label)
                && KraiCardFieldRules.Types.Contains(field.Type))
            .DistinctBy(field => field.Key)
            .ToList();

        return new KraiCardFieldsSettingsDto(fields, extra);
    }

    // An empty list of sources is read as "not set", never as "show nothing".
    private static IReadOnlyList<string>? Codes(IReadOnlyList<string>? codes)
    {
        var cleaned = codes?
            .Select(TextRules.TrimOrNull)
            .OfType<string>()
            .Select(code => code.ToLowerInvariant())
            .Distinct()
            .ToList();
        return cleaned is { Count: > 0 } ? cleaned : null;
    }

    private static IReadOnlyList<string> Ids(IReadOnlyList<string>? ids)
    {
        return ids?.Select(TextRules.TrimOrNull).OfType<string>().Distinct().ToList() ?? [];
    }
}
