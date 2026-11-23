using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Models.ProbesAndBadgesModule;
using ProjectK.Infrastructure.Integrations.Catalog;

namespace ProjectK.Infrastructure.Integrations.Catalog;

/// <summary>
/// The catalogue in memory. <see cref="BackgroundServices.CatalogSyncBackgroundService"/> swaps in each new fetch;
/// readers always see one whole version.
/// <para>
/// The край names on вмілості are laid over the fetch here rather than in
/// <see cref="CatalogMapping"/>: they come from the <c>Krais</c> table, which changes without a new
/// fetch, and the fetch arrives without the table. Each of the two rebuilds what readers see.
/// </para>
/// </summary>
internal sealed class CatalogStore : IBadgesCatalogService, IProbesCatalogService, ICatalogKraiNameService, IHonoursCatalogService
{
    private readonly object _gate = new();
    private CatalogState _fetched = CatalogState.Empty;
    private Dictionary<string, string> _kraiNames = new(StringComparer.OrdinalIgnoreCase);
    private CatalogState _state = CatalogState.Empty;
    private long _version;

    public CatalogState State => Volatile.Read(ref _state);

    public long Version => Interlocked.Read(ref _version);

    public bool IsLoaded => State.Badges.Count > 0 || State.Probes.Count > 0;

    public void Replace(CatalogState state)
    {
        lock (_gate)
        {
            _fetched = state;
            Publish();
        }
    }

    public void Name(string kraiCode, string name)
    {
        lock (_gate)
        {
            if (_kraiNames.TryGetValue(kraiCode, out var current) && current == name)
            {
                return;
            }

            _kraiNames = new Dictionary<string, string>(_kraiNames, StringComparer.OrdinalIgnoreCase) { [kraiCode] = name };
            Publish();
        }
    }

    /// <summary>Every край at once, as the table holds them; a code it leaves out keeps its name.</summary>
    public void NameAll(IEnumerable<KeyValuePair<string, string>> namesByCode)
    {
        lock (_gate)
        {
            var names = new Dictionary<string, string>(_kraiNames, StringComparer.OrdinalIgnoreCase);
            foreach (var (code, name) in namesByCode)
            {
                names[code] = name;
            }

            if (names.Count == _kraiNames.Count && names.All(pair => _kraiNames.GetValueOrDefault(pair.Key) == pair.Value))
            {
                return;
            }

            _kraiNames = names;
            Publish();
        }
    }

    private void Publish()
    {
        var fetched = _fetched;
        var badges = fetched.Badges
            .Select(badge => _kraiNames.TryGetValue(badge.KraiCode, out var name) && name != badge.Country ? badge with { Country = name } : badge)
            .ToList();

        Volatile.Write(ref _state, new CatalogState(fetched.Revision, fetched.Metadata, badges, fetched.Probes, fetched.AwardImages)
        {
            Honours = fetched.Honours
        });
        Interlocked.Increment(ref _version);
    }

    public BadgesMetadataDto Metadata => State.Metadata;

    IReadOnlyList<BadgeDto> IBadgesCatalogService.GetAll() => State.Badges;

    public BadgeDto? GetById(string id) => State.BadgesById.GetValueOrDefault(id);

    IReadOnlyList<ProbeModel> IProbesCatalogService.GetAll() => State.Probes;

    ProbeModel? IProbesCatalogService.GetById(string id) => State.ProbesById.GetValueOrDefault(id);

    IReadOnlyList<CatalogHonourDto> IHonoursCatalogService.GetAll() => State.Honours;

    CatalogHonourDto? IHonoursCatalogService.GetById(string id) => State.HonoursById.GetValueOrDefault(id);
}
