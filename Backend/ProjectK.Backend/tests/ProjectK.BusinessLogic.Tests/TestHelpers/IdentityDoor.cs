using Castle.DynamicProxy;
using Moq;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// The identity module's real door for a test: the services it is given answer for themselves, and every
/// other face forwards to <c>rest</c> — usually the test's <see cref="Mock{T}"/> of <see cref="IIdentityModule"/>.
/// </summary>
internal static class IdentityDoor
{
    private static readonly ProxyGenerator Proxies = new();

    public static IIdentityModule Over(
        IIdentityModule? rest = null,
        IResourcePermissionService? access = null,
        ICurrentPermissionsService? permissions = null,
        IResourceScopeReadService? scopes = null,
        IKurinCapabilitiesService? policies = null,
        IMemberFieldMaskService? fields = null,
        IReauthenticationService? reauthentication = null,
        IAccountProvisioningService? accounts = null,
        IPermissionChangeService? changes = null)
    {
        var fallback = rest ?? Mock.Of<IIdentityModule>();
        return new BusinessLogic.Modules.IdentityModule.IdentityModule(
            Own(changes, fallback),
            Own(accounts, fallback),
            Own(permissions, fallback),
            Own(policies, fallback),
            Own(fields, fallback),
            Own(reauthentication, fallback),
            Own(access, fallback),
            Own(scopes, fallback),
            new Lazy<AccountNameService>(() => throw new InvalidOperationException("This test gave the door no account names.")),
            new Lazy<MfaEnforcementService>(() => throw new InvalidOperationException("This test gave the door no MFA policy.")));
    }

    /// <summary>One face of the module over a door, for the module's own classes that take that face.</summary>
    public static T Face<T>(IIdentityModule door)
        where T : class =>
        Proxies.CreateInterfaceProxyWithoutTarget<T>(new Forward(door));

    private static Lazy<T> Own<T>(T? own, IIdentityModule rest)
        where T : class =>
        new(() => own ?? Face<T>(rest));

    private sealed class Forward : IInterceptor
    {
        private readonly IIdentityModule _door;

        public Forward(IIdentityModule door)
        {
            _door = door;
        }

        public void Intercept(Castle.DynamicProxy.IInvocation invocation)
        {
            var method = typeof(IIdentityModule).GetMethod(
                invocation.Method.Name,
                invocation.Method.GetParameters().Select(parameter => parameter.ParameterType).ToArray())
                ?? throw new MissingMethodException(nameof(IIdentityModule), invocation.Method.Name);
            invocation.ReturnValue = method.Invoke(_door, invocation.Arguments);
        }
    }
}
