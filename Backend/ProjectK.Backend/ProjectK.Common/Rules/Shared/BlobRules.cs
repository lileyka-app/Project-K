namespace ProjectK.Common.Rules.Shared;

/// <summary>
/// Builds the public address of a stored blob. The single place that does so.
/// <para>
/// Blob names are foldered — <c>{folder}/{yyyy}/{MM}/{guid}{ext}</c> — so each segment is escaped
/// separately. Escaping the whole name would turn the separators into <c>%2F</c> and address a
/// different blob; two of the four hand-rolled builders this replaced did exactly that.
/// </para>
/// </summary>
public static class BlobRules
{
    /// <summary>
    /// The public URL for <paramref name="blobName"/>, or <paramref name="fallback"/> when no public
    /// base URL is configured. Returns null for an empty blob name.
    /// </summary>
    public static string? Build(string? publicBaseUrl, string? blobName, string? fallback = null)
    {
        if (string.IsNullOrWhiteSpace(blobName))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            return fallback ?? blobName;
        }

        return $"{publicBaseUrl.TrimEnd('/')}/{EncodePath(blobName)}";
    }

    private static string EncodePath(string blobName) =>
        string.Join("/", blobName
            .Split('/', StringSplitOptions.RemoveEmptyEntries)
            .Select(Uri.EscapeDataString));

    public const string MemberPhotos = "member-photos";
    public const string GroupSilhouettes = "group-silhouettes";
    public const string KurinEmblems = "kurin-emblems";
    public const string ProbeProjectImages = "probe-project-images";
    public const string ThirdProbeCertificates = "third-probe-certificates";

    /// <summary>
    /// Not a scenario folder on purpose: nothing in the database references these blobs, and the
    /// orphan cleanup only sweeps <see cref="ScenarioFolders"/>, so an issue keeps its pictures.
    /// </summary>
    public const string FeedbackScreenshots = "feedback-screenshots";

    public static IReadOnlyCollection<string> ScenarioFolders { get; } =
    [
        MemberPhotos,
        GroupSilhouettes,
        KurinEmblems,
        ProbeProjectImages,
        ThirdProbeCertificates
    ];
}
