using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// The sessions a browser keeps for the accounts it is signed in to but not using, read from and
/// written back to their own httpOnly cookie. Shared by every slice that adds to or takes from it.
/// </summary>
internal interface ISavedSessionService
{
    /// <summary>The tokens that still name a live session, in the order given.</summary>
    Task<IReadOnlyList<SavedSessionModel>> ReadAsync(IEnumerable<string> tokens, CancellationToken cancellationToken);

    /// <summary>
    /// The list to write back: one session per account, the newest of each, none for the account now
    /// in use, and at most <see cref="SavedSessionService.MaxAccounts"/>. Every session left out is ended
    /// rather than dropped, so nothing stays alive that no cookie can reach any more.
    /// </summary>
    Task<IReadOnlyList<SavedSessionModel>> TidyAsync(
        IEnumerable<string> tokens,
        Guid activeUserKey,
        CancellationToken cancellationToken);
}

internal sealed class SavedSessionService : ISavedSessionService
{
    /// <summary>Enough for a work account and an admin one with room to spare; keeps the cookie small.</summary>
    public const int MaxAccounts = 5;

    private readonly ISessionService _refreshTokens;

    public SavedSessionService(ISessionService refreshTokens)
    {
        _refreshTokens = refreshTokens;
    }

    public async Task<IReadOnlyList<SavedSessionModel>> ReadAsync(IEnumerable<string> tokens, CancellationToken cancellationToken)
    {
        var sessions = new List<SavedSessionModel>();
        foreach (var token in tokens.Where(token => !string.IsNullOrWhiteSpace(token)).Distinct(StringComparer.Ordinal))
        {
            var session = await _refreshTokens.FindActiveAsync(token, cancellationToken);
            if (session is not null)
            {
                sessions.Add(new SavedSessionModel(session.Token, session.UserId, session.ExpiresAtUtc));
            }
        }

        return sessions;
    }

    public async Task<IReadOnlyList<SavedSessionModel>> TidyAsync(
        IEnumerable<string> tokens,
        Guid activeUserKey,
        CancellationToken cancellationToken)
    {
        var live = await ReadAsync(tokens, cancellationToken);
        var kept = new List<SavedSessionModel>();
        var accounts = new HashSet<Guid> { activeUserKey };

        // Newest last in the cookie, so walking backwards keeps the latest session of each account.
        foreach (var session in live.Reverse())
        {
            if (kept.Count < MaxAccounts && accounts.Add(session.UserKey))
            {
                kept.Add(session);
                continue;
            }

            await _refreshTokens.RevokeAsync(session.Token, cancellationToken);
        }

        kept.Reverse();
        return kept;
    }
}
