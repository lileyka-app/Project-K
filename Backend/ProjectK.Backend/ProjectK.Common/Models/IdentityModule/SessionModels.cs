using ProjectK.Common.Dtos.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>The accounts to list, and the live sessions behind them to write back to the cookie.</summary>
public sealed record SavedAccountsModel(IReadOnlyList<SavedAccountDto> Accounts, IReadOnlyList<SavedSessionModel> Saved);

/// <summary>
/// A live session this browser keeps for an account it is not using right now, so the person can
/// switch back to it without signing in again. The token never leaves the httpOnly cookie it came in.
/// </summary>
public sealed record SavedSessionModel(string Token, Guid UserKey, DateTime ExpiresAtUtc);

/// <summary>
/// The account switched to, and the sessions the browser keeps for the others — the one it just
/// left among them. The controller writes both cookies; only <see cref="Login"/> reaches the body.
/// </summary>
public sealed record SwitchedAccountModel(LoginUserDto Login, IReadOnlyList<SavedSessionModel> Saved);
