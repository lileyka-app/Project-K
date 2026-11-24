using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Behaviors;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.AuditModule.Services;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.BusinessLogic.Services.Caching;
using ProjectK.BusinessLogic.Services.Events;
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
using ProjectK.Common.Options.IdentityModule;
using ProjectK.Common.Options.KraiModule;
using ProjectK.Common.Options.KurinModule;
using ProjectK.Common.Rules.AgendaModule;
using ProjectK.Optimization.Extensions;

namespace ProjectK.BusinessLogic;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the request pipeline (MediatR with its behaviors, validators, mapping), the domain
    /// services and the options this project reads.
    /// </summary>
    public static IServiceCollection AddBusinessLogic(this IServiceCollection services, IConfiguration configuration)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            // Outer -> inner. Timing wraps everything; Validation fails fast; Transaction sits
            // around the handler.
            cfg.AddOpenBehavior(typeof(RequestTimingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
            cfg.AddOpenBehavior(typeof(TransactionBehavior<,>));
        });
        services.AddValidatorsFromAssembly(assembly, includeInternalTypes: true);
        services.AddWolfPackOptimization();

        services.Configure<KurinNumberOptions>(configuration.GetSection(KurinNumberOptions.SectionName));
        services.Configure<KraiOptions>(configuration.GetSection(KraiOptions.SectionName));
        services.Configure<LoginThrottleOptions>(configuration.GetSection(LoginThrottleOptions.SectionName));

        // The clock a kurin's week repeats by (DST-safe recurrence); Kyiv unless configured.
        AgendaRecurrenceRules.DefaultZone = AgendaRecurrenceRules.ResolveZone(configuration["Agenda:TimeZone"] ?? "Europe/Kyiv");

        services.AddScoped<IAccessContextResolver, AccessContextResolver>();
        services.AddScoped<ILoginResponseService, LoginResponseService>();
        services.AddSingleton<ILoginThrottle, LoginThrottle>();
        services.AddScoped<IReauthentication, Reauthentication>();
        services.AddScoped<ISavedSessionList, SavedSessionList>();
        services.AddScoped<IAccountProvisioningService, AccountProvisioningService>();
        services.AddScoped<ISystemSettingsService, SystemSettingsService>();
        services.AddScoped<KraiProfileService>();
        services.AddScoped<IKraiModule, Modules.KraiModule.KraiModule>();
        services.AddScoped<IKurinAccessPolicyReader, KurinAccessPolicyReader>();
        services.AddScoped<IResourceScopeReader, ResourceScopeReader>();
        services.AddScoped<IPermissionResolver, PermissionResolver>();
        services.AddScoped<IAccessSnapshotFactory, AccessSnapshotFactory>();
        services.AddSingleton<IAccessChangeStore, AccessChangeStore>();
        services.AddScoped<ICurrentPermissions, CurrentPermissions>();
        services.AddScoped<IMemberFieldAccess, MemberFieldAccess>();
        services.AddScoped<IKurinTagVisibility, KurinTagVisibilityService>();
        services.AddScoped<IKurinTagDirectory, KurinTagService>();
        services.AddScoped<IKurinDirectory, KurinService>();
        services.AddScoped<KraiProfileRevisionService>();
        services.AddScoped<IMfaEnforcementReader, MfaEnforcementReader>();
        services.AddScoped<ResourceAccessService>();
        services.AddScoped<IResourceAccessService>(sp =>
            new ResourceAccessServiceInstrumentationDecorator(
                sp.GetRequiredService<ResourceAccessService>(),
                sp.GetRequiredService<ILogger<ResourceAccessServiceInstrumentationDecorator>>()));

        services.AddSingleton<IBackendCache, MemoryBackendCache>();

        // Domain events. The in-process delivery is the only thing a broker would replace.
        services.AddScoped<IDomainEventPublisher, InProcessDomainEventPublisher>();

        services.AddScoped<KurinAuditService>();
        services.AddScoped<IAuditModule, Modules.AuditModule.AuditModule>();

        services.AddMemberModule();
        services.AddAgendaModule();
        services.AddDuesModule();
        services.AddScoreModule();
        services.AddKurinModule();
        services.AddScoped<RefreshTokenInvalidation>();

        services.AddScoped<KurinReportHeaderService>();
        services.AddScoped<KurinReportTagService>();
        services.AddScoped<KurinReportDataService>();

        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReviewNotificationRecipientService, ReviewNotificationRecipientService>();
        services.AddScoped<MembershipRequestNoticeService>();
        services.AddScoped<INotificationsModule, Modules.NotificationsModule.NotificationsModule>();

        services.AddScoped<IBadgeCatalogService, BadgeCatalogService>();
        services.AddScoped<IProbeCatalogService, ProbeCatalogService>();
        services.AddScoped<ProgressCatalogService>();
        services.AddScoped<IKurinCatalogService, KurinCatalogService>();

        services.AddScoped<MemberProgressService>();
        services.AddScoped<MemberProbeLineService>();
        services.AddScoped<IMemberProbeLineService>(sp => sp.GetRequiredService<MemberProbeLineService>());
        services.AddScoped<IProbesAndBadgesAccessService, ProbesAndBadgesAccessService>();
        services.AddScoped<ThirdProbeFileService>();
        services.AddScoped<IThirdProbeService, ThirdProbeService>();
        services.AddScoped<IGroupProbeEditions, GroupProbeEditionService>();
        services.AddScoped<BadgeDutyService>();
        services.AddScoped<Modules.ProbesAndBadgesModule.ProbesAndBadgesModule>();
        services.AddScoped<IProbesAndBadgesModule>(sp => sp.GetRequiredService<Modules.ProbesAndBadgesModule.ProbesAndBadgesModule>());
        services.AddScoped<IDutySource>(sp => sp.GetRequiredService<Modules.ProbesAndBadgesModule.ProbesAndBadgesModule>());

        return services;
    }

    private static void AddAgendaModule(this IServiceCollection services)
    {
        services.AddScoped<IAgendaAccessService, AgendaAccessService>();
        services.AddScoped<AgendaStatusService>();
        services.AddScoped<IAgendaRsvpService, AgendaRsvpService>();
        services.AddScoped<AgendaReadService>();
        services.AddScoped<AgendaViewerService>();
        services.AddScoped<AgendaRosterService>();
        services.AddScoped<AgendaCreatorService>();
        services.AddScoped<AgendaNameService>();
        services.AddScoped<AgendaTargetNameService>();
        services.AddScoped<AgendaNotificationRecipientService>();
        services.AddScoped<IAgendaModule, Modules.AgendaModule.AgendaModule>();
    }

    private static void AddDuesModule(this IServiceCollection services)
    {
        services.AddScoped<IDuesAccrualService, DuesAccrualService>();
        services.AddScoped<IDuesKurinShapeService, DuesKurinShapeService>();
        services.AddScoped<DuesAccountRowService>();
        services.AddScoped<DuesLedgerService>();
        services.AddScoped<DuesReadService>();
        services.AddScoped<DuesKraiService>();
        services.AddScoped<DuesNameService>();
        services.AddScoped<DuesConcessionGrantService>();
        services.AddScoped<DuesAccessService>();
        services.AddScoped<DuesEntryService>();
        services.AddScoped<DuesDutyService>();
        services.AddScoped<Modules.DuesModule.DuesModule>();
        services.AddScoped<IDuesModule>(sp => sp.GetRequiredService<Modules.DuesModule.DuesModule>());
        services.AddScoped<IDutySource>(sp => sp.GetRequiredService<Modules.DuesModule.DuesModule>());
    }

    private static void AddScoreModule(this IServiceCollection services)
    {
        services.AddScoped<ScoreAccessService>();
        services.AddScoped<ScoreBookService>();
        services.AddScoped<IScoreFactService, ScoreFactService>();
        services.AddScoped<ScoreTrailService>();
        services.AddScoped<ScoreDutyService>();
        services.AddScoped<Modules.ScoreModule.ScoreModule>();
        services.AddScoped<IScoreModule>(sp => sp.GetRequiredService<Modules.ScoreModule.ScoreModule>());
        services.AddScoped<IDutySource>(sp => sp.GetRequiredService<Modules.ScoreModule.ScoreModule>());
    }

    private static void AddKurinModule(this IServiceCollection services)
    {
        services.AddScoped<IMembershipDirectory, MembershipService>();
        services.AddScoped<PlastLevelDutyService>();
        services.AddScoped<KurinBranchRequesterService>();
        services.AddScoped<ProbeEditionStandingService>();
        services.AddScoped<Modules.KurinModule.KurinModule>();
        services.AddScoped<IKurinModule>(sp => sp.GetRequiredService<Modules.KurinModule.KurinModule>());
        services.AddScoped<IDutySource>(sp => sp.GetRequiredService<Modules.KurinModule.KurinModule>());
        services.AddScoped<IOfficeDirectory, OfficeService>();
        services.AddScoped<IKurinFounderWriter, KurinFounderService>();
        services.AddScoped<MembershipMoveService>();
        services.AddScoped<MembershipAskRoutingService>();
        services.AddScoped<ArchiveReachService>();
        services.AddSingleton<ArchiveDangerZoneStoreService>();
        services.AddScoped<ArchiveDangerZoneService>();
        services.AddScoped<ArchiveDeletionService>();
    }

    /// <summary>
    /// The member module registers itself: deleting this call takes the module out and breaks nothing
    /// else at compile time except the contract other modules hold.
    /// </summary>
    private static void AddMemberModule(this IServiceCollection services)
    {
        services.AddScoped<MemberDirectoryService>();
        services.AddScoped<MemberImportService>();
        services.AddScoped<IMemberModule, Modules.MemberModule.MemberModule>();
        services.AddScoped<ICurrentMember, CurrentMemberService>();
        services.AddScoped<IMemberProfileVerificationService, MemberProfileVerificationService>();
        services.AddScoped<MemberCardService>();
        services.AddScoped<PlastLevelConfirmationService>();
    }
}
