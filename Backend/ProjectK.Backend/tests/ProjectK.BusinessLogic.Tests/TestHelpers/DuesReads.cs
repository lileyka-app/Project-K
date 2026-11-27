using Moq;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>The dues module's real reads over a test's unit of work; charges are never brought up to date.</summary>
internal static class DuesReads
{
    public static DuesReadService Over(
        IUnitOfWork dues,
        IKurinModule? kurin = null,
        IMemberModule? members = null,
        TimeProvider? time = null,
        IKraiModule? krai = null)
        => new(
            dues,
            Mock.Of<IDuesChargeService>(),
            kurin ?? Mock.Of<IKurinModule>(),
            members ?? Mock.Of<IMemberModule>(),
            time ?? TimeProvider.System,
            krai ?? Mock.Of<IKraiModule>());
}
