using FluentValidation;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ProjectK.BusinessLogic.Behaviors;
using ProjectK.BusinessLogic.Modules.AgendaModule.Services;
using ProjectK.BusinessLogic.Modules.DuesModule.Services;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Modules.JournalModule.Services;
using ProjectK.BusinessLogic.Modules.KraiModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Services;
using ProjectK.BusinessLogic.Modules.MemberModule.Services;
using ProjectK.BusinessLogic.Modules.NotificationsModule.Services;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Services;
using ProjectK.BusinessLogic.Modules.ScoreModule.Services;
using ProjectK.BusinessLogic.Shared.Services;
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

        services.AddScoped<IAccessContextService, AccessContextService>();
        services.AddScoped<ILoginResponseService, LoginResponseService>();
        services.AddSingleton<ILoginThrottleService, LoginThrottleService>();
        services.AddScoped<IReauthenticationService, ReauthenticationService>();
        services.AddScoped<ISavedSessionService, SavedSessionService>();
        services.AddScoped<IAccountProvisioningService, AccountProvisioningService>();
        services.AddScoped<ISystemSettingsService, SystemSettingsService>();
        services.AddScoped<KraiProfileService>();
        services.AddScoped<IKraiModule, Modules.KraiModule.KraiModule>();
        services.AddScoped<IKurinAccessPolicyService, KurinAccessPolicyService>();
        services.AddScoped<IResourceScopeReadService, ResourceScopeReadService>();
        services.AddScoped<IPermissionService, PermissionService>();
        services.AddScoped<IAccessSnapshotService, AccessSnapshotService>();
        services.AddSingleton<IAccessChangeService, AccessChangeService>();
        services.AddScoped<ICurrentPermissionsService, CurrentPermissionsService>();
        services.AddScoped<IMemberFieldAccessService, MemberFieldAccessService>();
        services.AddScoped<IKurinTagVisibilityService, KurinTagVisibilityService>();
        services.AddScoped<IKurinTagService, KurinTagService>();
        services.AddScoped<IKurinService, KurinService>();
        services.AddScoped<KraiProfileRevisionService>();
        services.AddScoped<MfaEnforcementService>();
        services.AddScoped<ResourceAccessService>();
        services.AddScoped<IResourceAccessService>(sp =>
            new ResourceAccessInstrumentationService(
                sp.GetRequiredService<ResourceAccessService>(),
                sp.GetRequiredService<ILogger<ResourceAccessInstrumentationService>>()));
        services.AddScoped<DemoSeatService>();
        services.AddScoped<AccountNameService>();
        services.AddScoped<IIdentityModule, Modules.IdentityModule.IdentityModule>();

        services.AddSingleton<IBackendCacheService, MemoryBackendCacheService>();

        // Domain events. The in-process delivery is the only thing a broker would replace.
        services.AddScoped<IDomainEventPublisher, DomainEventPublisherService>();

        // The kurin and identity doors take their services as Lazy<T>: they ask each other, and built eagerly they would close a cycle.
        services.AddScoped(typeof(Lazy<>), typeof(LazyService<>));

        services.AddScoped<KurinJournalService>();
        services.AddScoped<IJournalModule, Modules.JournalModule.JournalModule>();

        services.AddMemberModule();
        services.AddAgendaModule();
        services.AddDuesModule();
        services.AddScoreModule();
        services.AddKurinModule();
        services.AddScoped<RefreshTokenInvalidationService>();

        services.AddScoped<KurinReportHeaderService>();
        services.AddScoped<KurinReportTagService>();
        services.AddScoped<KurinReportDataService>();

        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IReviewNotificationRecipientService, ReviewNotificationRecipientService>();
        services.AddScoped<MembershipTransferNoticeService>();
        services.AddScoped<INotificationsModule, Modules.NotificationsModule.NotificationsModule>();

        services.AddScoped<IBadgeCatalogService, BadgeCatalogService>();
        services.AddScoped<IProbeCatalogService, ProbeCatalogService>();
        services.AddScoped<ProgressCatalogService>();
        services.AddScoped<IKurinCatalogService, KurinCatalogService>();

        services.AddScoped<MemberProgressService>();
        services.AddScoped<MemberProbeSequenceService>();
        services.AddScoped<IMemberProbeSequenceService>(sp => sp.GetRequiredService<MemberProbeSequenceService>());
        services.AddScoped<IProbesAndBadgesAccessService, ProbesAndBadgesAccessService>();
        services.AddScoped<ThirdProbeFileService>();
        services.AddScoped<CampCertificateService>();
        services.AddScoped<IThirdProbeService, ThirdProbeService>();
        services.AddScoped<IGroupProbeEditionService, GroupProbeEditionService>();
        services.AddScoped<BadgeDutyService>();
        services.AddScoped<Modules.ProbesAndBadgesModule.ProbesAndBadgesModule>();
        services.AddScoped<IProbesAndBadgesModule>(sp => sp.GetRequiredService<Modules.ProbesAndBadgesModule.ProbesAndBadgesModule>());

        return services;
    }

    private static void AddAgendaModule(this IServiceCollection services)
    {
        services.AddScoped<IAgendaAccessService, AgendaAccessService>();
        services.AddScoped<AgendaStatusService>();
        services.AddScoped<IAgendaResponseService, AgendaResponseService>();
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
        services.AddScoped<IDuesChargeService, DuesChargeService>();
        services.AddScoped<IDuesKurinService, DuesKurinService>();
        services.AddScoped<DuesAccountRowService>();
        services.AddScoped<KurinDuesService>();
        services.AddScoped<DuesReadService>();
        services.AddScoped<DuesKraiService>();
        services.AddScoped<DuesNameService>();
        services.AddScoped<DuesConcessionGrantService>();
        services.AddScoped<DuesAccessService>();
        services.AddScoped<DuesEntryService>();
        services.AddScoped<DuesDutyService>();
        services.AddScoped<Modules.DuesModule.DuesModule>();
        services.AddScoped<IDuesModule>(sp => sp.GetRequiredService<Modules.DuesModule.DuesModule>());
    }

    private static void AddScoreModule(this IServiceCollection services)
    {
        services.AddScoped<ScoreAccessService>();
        services.AddScoped<KurinScoreService>();
        services.AddScoped<IScoreFactService, ScoreFactService>();
        services.AddScoped<ScoreHistoryService>();
        services.AddScoped<ScoreDutyService>();
        services.AddScoped<Modules.ScoreModule.ScoreModule>();
        services.AddScoped<IScoreModule>(sp => sp.GetRequiredService<Modules.ScoreModule.ScoreModule>());
    }

    private static void AddKurinModule(this IServiceCollection services)
    {
        services.AddScoped<IMembershipService, MembershipService>();
        services.AddScoped<PlastLevelDutyService>();
        services.AddScoped<UladChangeRequesterService>();
        services.AddScoped<ProbeEditionStandingService>();
        services.AddScoped<Modules.KurinModule.KurinModule>();
        services.AddScoped<IKurinModule>(sp => sp.GetRequiredService<Modules.KurinModule.KurinModule>());
        services.AddScoped<IOfficeService, OfficeService>();
        services.AddScoped<IKurinFounderService, KurinFounderService>();
        services.AddScoped<MembershipMoveService>();
        services.AddScoped<MembershipTransferOptionsService>();
        services.AddScoped<ArchiveScopeService>();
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
