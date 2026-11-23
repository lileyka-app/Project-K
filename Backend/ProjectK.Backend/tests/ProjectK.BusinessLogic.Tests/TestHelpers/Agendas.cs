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
    public static AgendaReadService Reads(IUnitOfWork unitOfWork, IMembershipDirectory? memberships = null)
    {
        var people = memberships ?? Mock.Of<IMembershipDirectory>();
        var offices = new OfficeDirectory(unitOfWork);
        var tags = KurinDirectories.TagsOver(unitOfWork);
        return new AgendaReadService(unitOfWork, people, offices, tags, new AgendaRosterService(people, offices, tags));
    }

    /// <summary>The agenda's door over the same reads, for another module; it sees no accounts.</summary>
    public static IAgendaModule Over(IUnitOfWork unitOfWork, IMembershipDirectory? memberships = null)
        => Door(Reads(unitOfWork, memberships), memberships);

    /// <summary>The agenda's door over <paramref name="reads"/> and, when given, <paramref name="viewers"/>.</summary>
    public static IAgendaModule Door(AgendaReadService reads, IMembershipDirectory? memberships = null, AgendaViewerService? viewers = null)
        => new BusinessLogic.Modules.AgendaModule.AgendaModule(
            reads,
            viewers ?? new AgendaViewerService(
                Mock.Of<ICurrentMember>(),
                memberships ?? Mock.Of<IMembershipDirectory>(),
                Mock.Of<IMemberDirectory>(),
                Mock.Of<IOfficeDirectory>(),
                Mock.Of<IKurinTagDirectory>(),
                Mock.Of<IResourceScopeReader>()));
}
