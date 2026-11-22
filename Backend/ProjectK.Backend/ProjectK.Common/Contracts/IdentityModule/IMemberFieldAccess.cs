using ProjectK.Common.Models.MemberModule;

namespace ProjectK.Common.Contracts.IdentityModule;

/// <summary>
/// The current request's <see cref="MemberFieldMaskModel"/>: what the caller may see of other people's
/// data under the policy of the kurin their token is scoped to. Worked out once per request.
/// </summary>
public interface IMemberFieldAccess
{
    /// <summary>The caller's mask.</summary>
    Task<MemberFieldMaskModel> ForViewerAsync(CancellationToken cancellationToken = default);
}
