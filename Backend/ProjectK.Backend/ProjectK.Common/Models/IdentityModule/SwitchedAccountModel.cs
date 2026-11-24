using ProjectK.Common.Dtos.IdentityModule;

namespace ProjectK.Common.Models.IdentityModule;

/// <summary>
/// The account switched to, and the sessions the browser keeps for the others — the one it just
/// left among them. The controller writes both cookies; only <see cref="Login"/> reaches the body.
/// </summary>
public sealed record SwitchedAccountModel(LoginUserDto Login, IReadOnlyList<SavedSessionModel> Saved);
