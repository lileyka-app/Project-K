using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProjectK.Common.Contracts.AgendaModule;
using ProjectK.Common.Contracts.AuditModule;
using ProjectK.Common.Contracts.DuesModule;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.KraiModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.NotificationsModule;
using ProjectK.Common.Contracts.ProbesAndBadgesModule;
using ProjectK.Common.Contracts.ScoreModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Infrastructure.Persistence;
using ProjectK.Infrastructure.Persistence.Repositories.AgendaModule;
using ProjectK.Infrastructure.Persistence.Repositories.AuditModule;
using ProjectK.Infrastructure.Persistence.Repositories.DuesModule;
using ProjectK.Infrastructure.Persistence.Repositories.IdentityModule;
using ProjectK.Infrastructure.Persistence.Repositories.KraiModule;
using ProjectK.Infrastructure.Persistence.Repositories.KurinModule;
using ProjectK.Infrastructure.Persistence.Repositories.MemberModule;
using ProjectK.Infrastructure.Persistence.Repositories.NotificationsModule;
using ProjectK.Infrastructure.Persistence.Repositories.ProbesAndBadgesModule;
using ProjectK.Infrastructure.Persistence.Repositories.ScoreModule;
using ProjectK.Common.Exceptions;

namespace ProjectK.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork, IMemberUnitOfWork, IDuesUnitOfWork, IScoreUnitOfWork, IAuditUnitOfWork
{
    private readonly AppDbContext _context;

    // Repositories are created on first access, since a request touches one or two of them. Plain
    // backing fields, not Lazy<T>: the UoW is scoped per request and used single-threaded, so no
    // synchronisation is needed.
    private IKurinRepository _kurins;
    private IGroupRepository _groups;
    private IMembershipRepository _memberships;
    private IMembershipRequestRepository _membershipRequests;
    private IMemberCardShareRepository _memberCardShares;
    private IKurinCardSharingRepository _kurinCardSharing;
    private IMemberRepository _members;
    private ILeadershipRepository _leaderships;
    private IKurinArchiveRepository _archive;
    private IPlanningSessionRepository _planningSessions;
    private IAgendaItemRepository _agendaItems;
    private IAgendaCategoryRepository _agendaCategories;
    private IKurinTagRepository _kurinTags;
    private IAgendaResponseRepository _agendaResponses;
    private IBadgeProgressRepository _badgeProgresses;
    private IProbeProgressRepository _probeProgresses;
    private IProbePointProgressRepository _probePointProgresses;
    private IProbeProjectRepository _probeProjects;
    private IMentorAssignmentRepository _mentorAssignments;
    private IMemberWarningRepository _memberWarnings;
    private IMemberAwardRepository _memberAwards;
    private IMemberLifeEntryRepository _memberLifeEntries;
    private IWaitlistRepository _waitlistEntries;
    private IKurinBranchRequestRepository _kurinBranchRequests;
    private IInvitationRepository _invitations;
    private IAppNotificationRepository _appNotifications;
    private IWebPushSubscriptionRepository _webPushSubscriptions;
    private ISystemSettingRepository _systemSettings;
    private IAppUserRepository _users;
    private IUserTileLayoutRepository _userTileLayouts;
    private IDismissedDutyRepository _dismissedDuties;
    private IKurinDuesRateRepository _kurinDuesRates;
    private IGroupDuesRateRepository _groupDuesRates;
    private IDuesConcessionRepository _duesConcessions;
    private IDuesConcessionGrantRepository _duesConcessionGrants;
    private IDuesChargeRepository _duesCharges;
    private IDuesEntryRepository _duesEntries;
    private IKurinDuesSettingsRepository _kurinDuesSettings;
    private IKurinScoreSettingsRepository _kurinScoreSettings;
    private IScoreRuleRepository _scoreRules;
    private IScoreAttendanceRateRepository _scoreAttendanceRates;
    private IScoreItemRepository _scoreItems;
    private IScoreStageRepository _scoreStages;
    private IScoreAttendanceRepository _scoreAttendances;
    private IScoreNotHeldOccurrenceRepository _scoreNotHeldOccurrences;
    private IScoreEntryRepository _scoreEntries;
    private IScoreGroupMoveRepository _scoreGroupMoves;
    private IScoreTrailEventRepository _scoreTrailEvents;
    private IPrivateScoreCriterionRepository _privateScoreCriteria;
    private IPrivateScoreEntryRepository _privateScoreEntries;

    private IResourceScopeRepository? _resourceScopes;
    private IKurinReportRepository? _kurinReports;
    private IKurinAuditRepository? _kurinAudit;
    private IKurinJournalRepository? _kurinJournal;
    private IKraiRepository _krais;

    public IKraiRepository Krais => _krais ??= new KraiRepository(_context);
    public IKurinRepository Kurins => _kurins ??= new KurinRepository(_context);
    public IKurinBranchRequestRepository KurinBranchRequests => _kurinBranchRequests ??= new KurinBranchRequestRepository(_context);
    public IGroupRepository Groups => _groups ??= new GroupRepository(_context);
    public IMembershipRepository Memberships => _memberships ??= new MembershipRepository(_context);
    public IMembershipRequestRepository MembershipRequests => _membershipRequests ??= new MembershipRequestRepository(_context);
    public IMemberCardShareRepository MemberCardShares => _memberCardShares ??= new MemberCardShareRepository(_context);
    public IKurinCardSharingRepository KurinCardSharing => _kurinCardSharing ??= new KurinCardSharingRepository(_context);
    public IMemberRepository Members => _members ??= new MemberRepository(_context);
    public IAppUserRepository Users => _users ??= new AppUserRepository(_context);
    public ILeadershipRepository Leaderships => _leaderships ??= new LeadershipRepository(_context);
    public IKurinArchiveRepository Archive => _archive ??= new KurinArchiveRepository(_context);
    public IPlanningSessionRepository PlanningSessions => _planningSessions ??= new PlanningSessionRepository(_context);
    public IAgendaItemRepository AgendaItems => _agendaItems ??= new AgendaItemRepository(_context);
    public IAgendaCategoryRepository AgendaCategories => _agendaCategories ??= new AgendaCategoryRepository(_context);
    public IKurinTagRepository KurinTags => _kurinTags ??= new KurinTagRepository(_context);
    public IAgendaResponseRepository AgendaResponses => _agendaResponses ??= new AgendaResponseRepository(_context);
    public IBadgeProgressRepository BadgeProgresses => _badgeProgresses ??= new BadgeProgressRepository(_context);
    public IProbeProgressRepository ProbeProgresses => _probeProgresses ??= new ProbeProgressRepository(_context);
    public IProbePointProgressRepository ProbePointProgresses => _probePointProgresses ??= new ProbePointProgressRepository(_context);
    public IProbeProjectRepository ProbeProjects => _probeProjects ??= new ProbeProjectRepository(_context);
    public IMentorAssignmentRepository MentorAssignments => _mentorAssignments ??= new MentorAssignmentRepository(_context);
    public IMemberWarningRepository MemberWarnings => _memberWarnings ??= new MemberWarningRepository(_context);
    public IMemberAwardRepository MemberAwards => _memberAwards ??= new MemberAwardRepository(_context);
    public IMemberLifeEntryRepository MemberLifeEntries => _memberLifeEntries ??= new MemberLifeEntryRepository(_context);
    public IWaitlistRepository WaitlistEntries => _waitlistEntries ??= new WaitlistRepository(_context);
    public IInvitationRepository Invitations => _invitations ??= new InvitationRepository(_context);
    public IAppNotificationRepository AppNotifications => _appNotifications ??= new AppNotificationRepository(_context);
    public IWebPushSubscriptionRepository WebPushSubscriptions => _webPushSubscriptions ??= new WebPushSubscriptionRepository(_context);
    public ISystemSettingRepository SystemSettings => _systemSettings ??= new SystemSettingRepository(_context);
    public IUserTileLayoutRepository UserTileLayouts => _userTileLayouts ??= new UserTileLayoutRepository(_context);
    public IDismissedDutyRepository DismissedDuties => _dismissedDuties ??= new DismissedDutyRepository(_context);
    public IKurinDuesRateRepository KurinDuesRates => _kurinDuesRates ??= new KurinDuesRateRepository(_context);
    public IGroupDuesRateRepository GroupDuesRates => _groupDuesRates ??= new GroupDuesRateRepository(_context);
    public IDuesConcessionRepository DuesConcessions => _duesConcessions ??= new DuesConcessionRepository(_context);
    public IDuesConcessionGrantRepository DuesConcessionGrants => _duesConcessionGrants ??= new DuesConcessionGrantRepository(_context);
    public IDuesChargeRepository DuesCharges => _duesCharges ??= new DuesChargeRepository(_context);
    public IDuesEntryRepository DuesEntries => _duesEntries ??= new DuesEntryRepository(_context);
    public IKurinDuesSettingsRepository KurinDuesSettings => _kurinDuesSettings ??= new KurinDuesSettingsRepository(_context);
    public IKurinScoreSettingsRepository KurinScoreSettings => _kurinScoreSettings ??= new KurinScoreSettingsRepository(_context);
    public IScoreRuleRepository ScoreRules => _scoreRules ??= new ScoreRuleRepository(_context);
    public IScoreAttendanceRateRepository ScoreAttendanceRates => _scoreAttendanceRates ??= new ScoreAttendanceRateRepository(_context);
    public IScoreItemRepository ScoreItems => _scoreItems ??= new ScoreItemRepository(_context);
    public IScoreStageRepository ScoreStages => _scoreStages ??= new ScoreStageRepository(_context);
    public IScoreAttendanceRepository ScoreAttendances => _scoreAttendances ??= new ScoreAttendanceRepository(_context);
    public IScoreNotHeldOccurrenceRepository ScoreNotHeldOccurrences => _scoreNotHeldOccurrences ??= new ScoreNotHeldOccurrenceRepository(_context);
    public IScoreEntryRepository ScoreEntries => _scoreEntries ??= new ScoreEntryRepository(_context);
    public IScoreGroupMoveRepository ScoreGroupMoves => _scoreGroupMoves ??= new ScoreGroupMoveRepository(_context);
    public IScoreTrailEventRepository ScoreTrailEvents => _scoreTrailEvents ??= new ScoreTrailEventRepository(_context);
    public IPrivateScoreCriterionRepository PrivateScoreCriteria => _privateScoreCriteria ??= new PrivateScoreCriterionRepository(_context);
    public IPrivateScoreEntryRepository PrivateScoreEntries => _privateScoreEntries ??= new PrivateScoreEntryRepository(_context);
    public IResourceScopeRepository ResourceScopes => _resourceScopes ??= new ResourceScopeRepository(_context);
    public IKurinReportRepository KurinReports => _kurinReports ??= new KurinReportRepository(_context);
    public IKurinAuditRepository KurinAudit => _kurinAudit ??= new KurinAuditRepository(_context);
    public IKurinJournalRepository KurinJournal => _kurinJournal ??= new KurinJournalRepository(_context);

    public UnitOfWork(AppDbContext context)
    {
        _context = context;
    }

    public async Task<int> SaveChangesAsync(CancellationToken token = default)
    {
        try
        {
            return await _context.SaveChangesAsync(token);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The whole save rolled back; rows it tried to add must not ride along on the next save.
            foreach (var added in _context.ChangeTracker.Entries().Where(e => e.State == EntityState.Added).ToList())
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
        return new EfCoreUnitOfWorkTransaction(await _context.Database.BeginTransactionAsync(token));
    }
}
