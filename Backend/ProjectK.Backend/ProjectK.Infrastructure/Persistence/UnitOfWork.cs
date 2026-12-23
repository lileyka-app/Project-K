using Microsoft.Data.SqlClient;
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
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Exceptions;
using ProjectK.Infrastructure.Persistence.Repositories.AgendaModule;
using ProjectK.Infrastructure.Persistence.Repositories.DuesModule;
using ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;
using ProjectK.Infrastructure.Persistence.Repositories.JournalModule;
using ProjectK.Infrastructure.Persistence.Repositories.KraiModule;
using ProjectK.Infrastructure.Persistence.Repositories.KurinModule;
using ProjectK.Infrastructure.Persistence.Repositories.MemberModule;
using ProjectK.Infrastructure.Persistence.Repositories.NotificationsModule;
using ProjectK.Infrastructure.Persistence.Repositories.ProbesAndBadgesModule;
using ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;

namespace ProjectK.Infrastructure.Persistence;

public class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    // Repositories are created on first access, since a request touches one or two of them. Plain
    // backing fields, not Lazy<T>: the UoW is scoped per request and used single-threaded, so no
    // synchronisation is needed.
    private IKurinRepository? _kurins;
    private IGroupRepository? _groups;
    private IMembershipRepository? _memberships;
    private IMembershipTransferRepository? _membershipTransfers;
    private IMemberCardShareRepository? _memberCardShares;
    private IKurinCardSharingRepository? _kurinCardSharing;
    private IMemberRepository? _members;
    private ILeadershipRepository? _leaderships;
    private IKurinArchiveRepository? _archive;
    private IPlanningSessionRepository? _planningSessions;
    private IAgendaItemRepository? _agendaItems;
    private IAgendaCategoryRepository? _agendaCategories;
    private IKurinTagRepository? _kurinTags;
    private IAgendaResponseRepository? _agendaResponses;
    private IBadgeProgressRepository? _badgeProgresses;
    private IProbeProgressRepository? _probeProgresses;
    private IProbePointProgressRepository? _probePointProgresses;
    private IProbeProjectRepository? _probeProjects;
    private IMentorAssignmentRepository? _mentorAssignments;
    private IMemberWarningRepository? _memberWarnings;
    private IMemberAwardRepository? _memberAwards;
    private IMemberLifeEntryRepository? _memberLifeEntries;
    private IWaitlistRepository? _waitlistEntries;
    private IUladChangeRepository? _uladChanges;
    private IAccountInvitationRepository? _accountInvitations;
    private IAppNotificationRepository? _appNotifications;
    private IWebPushSubscriptionRepository? _webPushSubscriptions;
    private ISystemSettingRepository? _systemSettings;
    private IAppUserRepository? _users;
    private IUserTileLayoutRepository? _userTileLayouts;
    private IDismissedDutyRepository? _dismissedDuties;
    private IKurinDuesRateRepository? _kurinDuesRates;
    private IGroupDuesRateRepository? _groupDuesRates;
    private IDuesConcessionRepository? _duesConcessions;
    private IDuesConcessionGrantRepository? _duesConcessionGrants;
    private IDuesChargeRepository? _duesCharges;
    private IDuesEntryRepository? _duesEntries;
    private IKurinDuesSettingsRepository? _kurinDuesSettings;
    private IKurinScoreSettingsRepository? _kurinScoreSettings;
    private IScoreRuleRepository? _scoreRules;
    private IScoreAttendanceRateRepository? _scoreAttendanceRates;
    private IScoreItemRepository? _scoreItems;
    private IScoreStageRepository? _scoreStages;
    private IScoreAttendanceRepository? _scoreAttendances;
    private IScoreNotHeldOccurrenceRepository? _scoreNotHeldOccurrences;
    private IScoreEntryRepository? _scoreEntries;
    private IScoreGroupMoveRepository? _scoreGroupMoves;
    private IScoreHistoryRepository? _scoreHistory;
    private IKvBookCriterionRepository? _kvBookCriteria;
    private IKvBookEntryRepository? _kvBookEntries;

    private IResourceScopeRepository? _resourceScopes;
    private IKurinReportRepository? _kurinReports;
    private IKurinJournalEntryRepository? _kurinJournalEntries;
    private IKurinJournalRepository? _kurinJournal;
    private IKraiRepository? _krais;

    public IKraiRepository Krais => _krais ??= new KraiRepository(context);
    public IKurinRepository Kurins => _kurins ??= new KurinRepository(context);
    public IUladChangeRepository UladChanges => _uladChanges ??= new UladChangeRepository(context);
    public IGroupRepository Groups => _groups ??= new GroupRepository(context);
    public IMembershipRepository Memberships => _memberships ??= new MembershipRepository(context);
    public IMembershipTransferRepository MembershipTransfers => _membershipTransfers ??= new MembershipTransferRepository(context);
    public IMemberCardShareRepository MemberCardShares => _memberCardShares ??= new MemberCardShareRepository(context);
    public IKurinCardSharingRepository KurinCardSharing => _kurinCardSharing ??= new KurinCardSharingRepository(context);
    public IMemberRepository Members => _members ??= new MemberRepository(context);
    public IAppUserRepository Users => _users ??= new AppUserRepository(context);
    public ILeadershipRepository Leaderships => _leaderships ??= new LeadershipRepository(context);
    public IKurinArchiveRepository Archive => _archive ??= new KurinArchiveRepository(context);
    public IPlanningSessionRepository PlanningSessions => _planningSessions ??= new PlanningSessionRepository(context);
    public IAgendaItemRepository AgendaItems => _agendaItems ??= new AgendaItemRepository(context);
    public IAgendaCategoryRepository AgendaCategories => _agendaCategories ??= new AgendaCategoryRepository(context);
    public IKurinTagRepository KurinTags => _kurinTags ??= new KurinTagRepository(context);
    public IAgendaResponseRepository AgendaResponses => _agendaResponses ??= new AgendaResponseRepository(context);
    public IBadgeProgressRepository BadgeProgresses => _badgeProgresses ??= new BadgeProgressRepository(context);
    public IProbeProgressRepository ProbeProgresses => _probeProgresses ??= new ProbeProgressRepository(context);
    public IProbePointProgressRepository ProbePointProgresses => _probePointProgresses ??= new ProbePointProgressRepository(context);
    public IProbeProjectRepository ProbeProjects => _probeProjects ??= new ProbeProjectRepository(context);
    public IMentorAssignmentRepository MentorAssignments => _mentorAssignments ??= new MentorAssignmentRepository(context);
    public IMemberWarningRepository MemberWarnings => _memberWarnings ??= new MemberWarningRepository(context);
    public IMemberAwardRepository MemberAwards => _memberAwards ??= new MemberAwardRepository(context);
    public IMemberLifeEntryRepository MemberLifeEntries => _memberLifeEntries ??= new MemberLifeEntryRepository(context);
    public IWaitlistRepository WaitlistEntries => _waitlistEntries ??= new WaitlistRepository(context);
    public IAccountInvitationRepository AccountInvitations => _accountInvitations ??= new AccountInvitationRepository(context);
    public IAppNotificationRepository AppNotifications => _appNotifications ??= new AppNotificationRepository(context);
    public IWebPushSubscriptionRepository WebPushSubscriptions => _webPushSubscriptions ??= new WebPushSubscriptionRepository(context);
    public ISystemSettingRepository SystemSettings => _systemSettings ??= new SystemSettingRepository(context);
    public IUserTileLayoutRepository UserTileLayouts => _userTileLayouts ??= new UserTileLayoutRepository(context);
    public IDismissedDutyRepository DismissedDuties => _dismissedDuties ??= new DismissedDutyRepository(context);
    public IKurinDuesRateRepository KurinDuesRates => _kurinDuesRates ??= new KurinDuesRateRepository(context);
    public IGroupDuesRateRepository GroupDuesRates => _groupDuesRates ??= new GroupDuesRateRepository(context);
    public IDuesConcessionRepository DuesConcessions => _duesConcessions ??= new DuesConcessionRepository(context);
    public IDuesConcessionGrantRepository DuesConcessionGrants => _duesConcessionGrants ??= new DuesConcessionGrantRepository(context);
    public IDuesChargeRepository DuesCharges => _duesCharges ??= new DuesChargeRepository(context);
    public IDuesEntryRepository DuesEntries => _duesEntries ??= new DuesEntryRepository(context);
    public IKurinDuesSettingsRepository KurinDuesSettings => _kurinDuesSettings ??= new KurinDuesSettingsRepository(context);
    public IKurinScoreSettingsRepository KurinScoreSettings => _kurinScoreSettings ??= new KurinScoreSettingsRepository(context);
    public IScoreRuleRepository ScoreRules => _scoreRules ??= new ScoreRuleRepository(context);
    public IScoreAttendanceRateRepository ScoreAttendanceRates => _scoreAttendanceRates ??= new ScoreAttendanceRateRepository(context);
    public IScoreItemRepository ScoreItems => _scoreItems ??= new ScoreItemRepository(context);
    public IScoreStageRepository ScoreStages => _scoreStages ??= new ScoreStageRepository(context);
    public IScoreAttendanceRepository ScoreAttendances => _scoreAttendances ??= new ScoreAttendanceRepository(context);
    public IScoreNotHeldOccurrenceRepository ScoreNotHeldOccurrences => _scoreNotHeldOccurrences ??= new ScoreNotHeldOccurrenceRepository(context);
    public IScoreEntryRepository ScoreEntries => _scoreEntries ??= new ScoreEntryRepository(context);
    public IScoreGroupMoveRepository ScoreGroupMoves => _scoreGroupMoves ??= new ScoreGroupMoveRepository(context);
    public IScoreHistoryRepository ScoreHistory => _scoreHistory ??= new ScoreHistoryRepository(context);
    public IKvBookCriterionRepository KvBookCriteria => _kvBookCriteria ??= new KvBookCriterionRepository(context);
    public IKvBookEntryRepository KvBookEntries => _kvBookEntries ??= new KvBookEntryRepository(context);
    public IResourceScopeRepository ResourceScopes => _resourceScopes ??= new ResourceScopeRepository(context);
    public IKurinReportRepository KurinReports => _kurinReports ??= new KurinReportRepository(context);
    public IKurinJournalEntryRepository KurinJournalEntries => _kurinJournalEntries ??= new KurinJournalEntryRepository(context);
    public IKurinJournalRepository KurinJournal => _kurinJournal ??= new KurinJournalRepository(context);

    public async Task<int> SaveChangesAsync(CancellationToken token = default)
    {
        try
        {
            return await context.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The whole save rolled back; rows it tried to add must not ride along on the next save.
            foreach (var added in context.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
            {
                added.State = EntityState.Detached;
            }

            throw new DuplicateRowException(exception);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw new StaleRowException(exception);
        }
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken token = default)
    {
        return new UnitOfWorkTransactionService(await context.Database.BeginTransactionAsync(token));
    }
}
