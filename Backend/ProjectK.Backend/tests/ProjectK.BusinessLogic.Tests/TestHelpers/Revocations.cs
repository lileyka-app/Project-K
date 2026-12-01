using ProjectK.BusinessLogic.Modules.IdentityModule.Services;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>The revocation a security change runs, over a session store the test watches.</summary>
internal static class Revocations
{
    public static RefreshTokenInvalidationService Of(
        ISessionService refreshTokens,
        IDomainEventPublisher? events = null) =>
        new(refreshTokens, events ?? new Mock<IDomainEventPublisher>().Object);
}
