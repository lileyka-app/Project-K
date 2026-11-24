using ProjectK.Common.Entities.IdentityModule;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Modules.IdentityModule.Services;

/// <summary>
/// Works out what an account may do in the kurin it is currently in. Every token minted, every
/// "is this person privileged" question and every screen that shows someone's role goes through
/// here, so there is exactly one answer and it is always kurin-aware.
/// <para>
/// It replaces reading identity roles. Those said what a person was <i>anywhere</i>, which stopped
/// being a sensible thing to say the moment a person could belong to two kurins.
/// </para>
/// </summary>
internal interface IAccessContextService
{
    /// <summary>
    /// The account's roles and scope as things stand. The kurin is the one the account is scoped
    /// into; offices held elsewhere do not count towards it.
    /// </summary>
    Task<AccessContextModel> ResolveAsync(Guid userKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// The same for an account already loaded. The sign-in paths have one in hand and would
    /// otherwise fetch it a second time to answer a question they could already answer.
    /// </summary>
    Task<AccessContextModel> ResolveAsync(AppUser user, CancellationToken cancellationToken = default);
}
