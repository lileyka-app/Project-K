namespace ProjectK.Infrastructure.Integrations.Logging;

/// <summary>What one account was last seen from: masked networks and browser hashes, each with when.</summary>
internal sealed class KnownPlacesModel
{
    private const int MaxEach = 16;

    private readonly Dictionary<string, DateTimeOffset> _networks = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _devices = new(StringComparer.Ordinal);

    /// <summary>
    /// Records one request after forgetting what is older than <paramref name="window"/>: whether the
    /// account had no places yet, whether the network and the browser are new, and its other networks, latest first.
    /// </summary>
    public (bool FirstSight, bool NewNetwork, bool NewDevice, string[] OtherNetworks) Visit(string network, string device, DateTimeOffset now, TimeSpan window)
    {
        Forget(_networks, now - window);
        Forget(_devices, now - window);

        var firstSight = _networks.Count == 0;
        var others = _networks
            .OrderByDescending(entry => entry.Value)
            .Select(entry => entry.Key)
            .Where(known => !string.Equals(known, network, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        return (firstSight, See(_networks, network, now), See(_devices, device, now), others);
    }

    private static void Forget(Dictionary<string, DateTimeOffset> map, DateTimeOffset before)
    {
        foreach (var stale in map.Where(entry => entry.Value < before).Select(entry => entry.Key).ToList())
        {
            map.Remove(stale);
        }
    }

    /// <summary>Marks the value seen now; true when it was not known yet. The oldest goes past the cap.</summary>
    private static bool See(Dictionary<string, DateTimeOffset> map, string value, DateTimeOffset now)
    {
        var isNew = !map.ContainsKey(value);
        map[value] = now;
        if (map.Count > MaxEach)
        {
            map.Remove(map.MinBy(entry => entry.Value).Key);
        }

        return isNew;
    }
}
