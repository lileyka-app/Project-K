using Moq;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;

namespace ProjectK.BusinessLogic.Tests.TestHelpers;

/// <summary>The agenda's real reads over a test's unit of work, so its agenda repository setups answer.</summary>
internal static class Agendas
{
    /// <summary>The read service itself, for a handler inside the agenda module.</summary>
    public static AgendaReadService Reads(IUnitOfWork unitOfWork, IKurinModule? memberships = null)
    {
        var people = memberships ?? Mock.Of<IKurinModule>();
        return new AgendaReadService(unitOfWork, KurinDirectories.Reads(unitOfWork, people), new AgendaRosterService(people));
    }

    /// <summary>The agenda's door over the same reads, for another module; it sees no accounts.</summary>
    public static IAgendaModule Over(IUnitOfWork unitOfWork, IKurinModule? memberships = null)
        => Door(Reads(unitOfWork, memberships), memberships);

    /// <summary>The agenda's door over <paramref name="reads"/> and, when given, <paramref name="viewers"/>.</summary>
    public static IAgendaModule Door(AgendaReadService reads, IKurinModule? memberships = null, AgendaViewerService? viewers = null)
        => new BusinessLogic.Modules.AgendaModule.AgendaModule(
            reads,
            viewers ?? new AgendaViewerService(
                Mock.Of<ICurrentMember>(),
                memberships ?? Mock.Of<IKurinModule>(),
                Mock.Of<IMemberModule>(),
                Mock.Of<IResourceScopeReader>()));
}
