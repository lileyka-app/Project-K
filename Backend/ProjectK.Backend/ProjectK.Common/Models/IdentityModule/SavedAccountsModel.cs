using ProjectK.Common.Dtos.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>The accounts to list, and the live sessions behind them to write back to the cookie.</summary>
public sealed record SavedAccountsModel(IReadOnlyList<SavedAccountDto> Accounts, IReadOnlyList<SavedSessionModel> Saved);
