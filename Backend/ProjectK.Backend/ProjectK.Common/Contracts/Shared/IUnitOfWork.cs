using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.ScoreModule;

namespace ProjectK.Common.Contracts.Shared;

/// <summary>
/// The one unit of work: every repository on the request's DbContext, saved together. A module
/// touches only its own tables; the architecture tests (<c>ModuleBoundaryRules</c>,
/// <c>MemberBoundaryRules</c>) fail the build when a handler reaches another module's repository.
/// </summary>
public interface IUnitOfWork
{
    IKraiRepository Krais { get; }
    IKurinRepository Kurins { get; }
    IKurinBranchRequestRepository KurinBranchRequests { get; }
    IGroupRepository Groups { get; }
    IMembershipRepository Memberships { get; }
    IMembershipRequestRepository MembershipRequests { get; }
    IMemberCardShareRepository MemberCardShares { get; }
    IKurinCardSharingRepository KurinCardSharing { get; }
    ILeadershipRepository Leaderships { get; }
    IKurinArchiveRepository Archive { get; }
    IPlanningSessionRepository PlanningSessions { get; }
    IAgendaItemRepository AgendaItems { get; }
    IAgendaCategoryRepository AgendaCategories { get; }
    IKurinTagRepository KurinTags { get; }
    IAgendaResponseRepository AgendaResponses { get; }
    IBadgeProgressRepository BadgeProgresses { get; }
    IProbeProgressRepository ProbeProgresses { get; }
    IProbePointProgressRepository ProbePointProgresses { get; }
    IProbeProjectRepository ProbeProjects { get; }
    IMentorAssignmentRepository MentorAssignments { get; }
    IWaitlistRepository WaitlistEntries { get; }
    IInvitationRepository Invitations { get; }
    IAppNotificationRepository AppNotifications { get; }
    IWebPushSubscriptionRepository WebPushSubscriptions { get; }
    ISystemSettingRepository SystemSettings { get; }
    IUserTileLayoutRepository UserTileLayouts { get; }
    IDismissedDutyRepository DismissedDuties { get; }
    IAppUserRepository Users { get; }

    IMemberRepository Members { get; }
    IMemberAwardRepository MemberAwards { get; }
    IMemberWarningRepository MemberWarnings { get; }
    IMemberLifeEntryRepository MemberLifeEntries { get; }

    IKurinDuesRateRepository KurinDuesRates { get; }
    IGroupDuesRateRepository GroupDuesRates { get; }
    IDuesConcessionRepository DuesConcessions { get; }
    IDuesConcessionGrantRepository DuesConcessionGrants { get; }
    IDuesChargeRepository DuesCharges { get; }
    IDuesEntryRepository DuesEntries { get; }
    IKurinDuesSettingsRepository KurinDuesSettings { get; }

    IKurinScoreSettingsRepository KurinScoreSettings { get; }
    IScoreRuleRepository ScoreRules { get; }
    IScoreAttendanceRateRepository ScoreAttendanceRates { get; }
    IScoreItemRepository ScoreItems { get; }
    IScoreStageRepository ScoreStages { get; }
    IScoreAttendanceRepository ScoreAttendances { get; }
    IScoreNotHeldOccurrenceRepository ScoreNotHeldOccurrences { get; }
    IScoreEntryRepository ScoreEntries { get; }
    IScoreGroupMoveRepository ScoreGroupMoves { get; }
    IScoreTrailEventRepository ScoreTrailEvents { get; }
    IPrivateScoreCriterionRepository PrivateScoreCriteria { get; }
    IPrivateScoreEntryRepository PrivateScoreEntries { get; }

    /// <summary>Journal writes; only <c>IJournalModule</c> uses it, so the actor and private data are always handled.</summary>
    IKurinJournalEntryRepository KurinJournalEntries { get; }
    IKurinJournalRepository KurinJournal { get; }

    /// <summary>Where a resource stands (kurin, гурток, owner) and which гуртки an account leads: what authorization reads.</summary>
    IResourceScopeRepository ResourceScopes { get; }

    /// <summary>Everything the kurin's PDF report reads, in the few queries it needs.</summary>
    IKurinReportRepository KurinReports { get; }

    Task<int> SaveChangesAsync(CancellationToken token = default);
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken token = default);
}
