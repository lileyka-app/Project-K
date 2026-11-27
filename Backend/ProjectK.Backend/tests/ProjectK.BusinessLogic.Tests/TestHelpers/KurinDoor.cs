using Castle.DynamicProxy;
using Moq;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.KurinModule;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>
/// The kurin's real door for a test: the services it is given answer for themselves, and every other face
/// forwards to <c>rest</c> — usually the test's <see cref="Mock{T}"/> of <see cref="IKurinModule"/>, so its
/// setups keep answering whichever face a class asks.
/// </summary>
internal static class KurinDoor
{
    private static readonly ProxyGenerator Proxies = new();

    public static IKurinModule Over(
        IKurinModule? rest = null,
        IKurinService? kurins = null,
        IKurinTagService? tags = null,
        IKurinTagVisibilityService? tagVisibility = null,
        IMembershipService? memberships = null,
        IOfficeService? offices = null,
        IGroupProbeEditionService? probeEditions = null,
        IKurinFounderService? founders = null,
        PlastLevelDutyService? duties = null)
    {
        var fallback = rest ?? Mock.Of<IKurinModule>();
        return new BusinessLogic.Modules.KurinModule.KurinModule(
            Own(kurins, fallback),
            Own(tags, fallback),
            Own(tagVisibility, fallback),
            Own(memberships, fallback),
            Own(offices, fallback),
            Own(probeEditions, fallback),
            Own(founders, fallback),
            new Lazy<PlastLevelDutyService>(() => duties ?? throw new InvalidOperationException("This test gave the door no duty service.")));
    }

    /// <summary>One face of the module over a door, for the module's own classes that take that face.</summary>
    public static T Face<T>(IKurinModule door)
        where T : class =>
        Proxies.CreateInterfaceProxyWithoutTarget<T>(new Forward(door));

    private static Lazy<T> Own<T>(T? own, IKurinModule rest)
        where T : class =>
        new(() => own ?? Face<T>(rest));

    private sealed class Forward : IInterceptor
    {
        private readonly IKurinModule _door;

        public Forward(IKurinModule door)
        {
            _door = door;
        }

        public void Intercept(Castle.DynamicProxy.IInvocation invocation)
        {
            var method = typeof(IKurinModule).GetMethod(
                invocation.Method.Name,
                invocation.Method.GetParameters().Select(parameter => parameter.ParameterType).ToArray())
                ?? throw new MissingMethodException(nameof(IKurinModule), invocation.Method.Name);
            invocation.ReturnValue = method.Invoke(_door, invocation.Arguments);
        }
    }
}
