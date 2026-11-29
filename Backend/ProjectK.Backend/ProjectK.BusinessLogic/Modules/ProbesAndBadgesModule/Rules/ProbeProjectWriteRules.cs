using System.Text.RegularExpressions;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.ProbesAndBadgesModule;

namespace ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Rules;

/// <summary>
/// The refusals a write to the third probe answers with.
/// <para>
/// Reads the pictures out of a project's Markdown. Only the project's own pictures may stand
/// there: an outside address would show a stranger's file, and tell its host who looked.
/// </para>
/// </summary>
internal static partial class ProbeProjectWriteRules
{
    public static ServiceResult<T> Refuse<T>(string code, string message) =>
        ServiceResult<T>.Failure(ResultType.BadRequest, code, message);

    /// <summary>The third probe's files would outgrow what one person may store.</summary>
    public static ServiceResult<ThirdProbeDto> StorageFull() =>
        Refuse<ThirdProbeDto>(
            ProbesAndBadgesErrors.StorageFull, $"The third probe's files would take more than {ProbeProjectRules.MaxStoredBytes / (1024 * 1024)} MB.");

    [GeneratedRegex(@"!\[[^\]]*\]\(([^)\s]*)\)")]
    private static partial Regex ImagePattern();

    /// <summary>
    /// The keys of the pictures in <paramref name="texts"/>, in order; null when a picture points
    /// anywhere but at <c>project-image:{key}</c>.
    /// </summary>
    public static IReadOnlyList<Guid>? ImageKeys(params string[] texts)
    {
        var keys = new List<Guid>();
        foreach (Match match in texts.SelectMany(text => ImagePattern().Matches(text)))
        {
            var target = match.Groups[1].Value;
            if (!target.StartsWith(ProbeProjectRules.ImageScheme, StringComparison.Ordinal)
                || !Guid.TryParse(target[ProbeProjectRules.ImageScheme.Length..], out var key))
            {
                return null;
            }

            keys.Add(key);
        }

        return keys;
    }
}
