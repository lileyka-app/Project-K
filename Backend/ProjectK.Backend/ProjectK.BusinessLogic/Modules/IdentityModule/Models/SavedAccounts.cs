using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Models;

/// <summary>The accounts to list, and the live sessions behind them to write back to the cookie.</summary>
public sealed record SavedAccounts(IReadOnlyList<SavedAccountDto> Accounts, IReadOnlyList<SavedSessionModel> Saved);
