using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Routing;
using ProjectK.API.Controllers.AgendaModule;
using ProjectK.API.Controllers.DemoModule;
using ProjectK.API.Controllers.DevModule;
using ProjectK.API.Controllers.DuesModule;
using ProjectK.API.Controllers.IdentityModule;
using ProjectK.API.Controllers.JournalModule;
using ProjectK.API.Controllers.KraiModule;
using ProjectK.API.Controllers.KurinModule;
using ProjectK.API.Controllers.MemberModule;
using ProjectK.API.Controllers.NotificationsModule;
using ProjectK.API.Controllers.ProbesAndBadgesModule;
using ProjectK.API.Controllers.ScoreModule;
using ProjectK.API.Controllers.TestModule;
using ProjectK.API.Requests;
using ProjectK.API.Security;
using ProjectK.BusinessLogic.Modules.AgendaModule.Features.Agenda;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.PlanningSession;
using ProjectK.BusinessLogic.Modules.MemberModule.Features.MemberAward;
using ProjectK.Common.Dtos.AgendaModule;
using ProjectK.Common.Dtos.AgendaModule.Requests;
using ProjectK.Common.Dtos.DuesModule.Requests;
using ProjectK.Common.Dtos.IdentityModule.Requests;
using ProjectK.Common.Dtos.KraiModule.Requests;
using ProjectK.Common.Dtos.KurinModule.Requests;
using ProjectK.Common.Dtos.MemberModule.Requests;
using ProjectK.Common.Dtos.ProbesAndBadgesModule.Requests;
using ProjectK.Common.Dtos.ScoreModule.Requests;
using ProjectK.Common.Enums.AgendaModule;
using ProjectK.Common.Enums.IdentityModule;

namespace ProjectK.API.Tests.Security;

public class AuthorizationBaselineMatrixTests
{
    [Theory]
    [MemberData(nameof(PolicyEndpoints))]
    public void Endpoint_ShouldHaveExpectedPolicy(MethodInfo action, string policy)
    {
        var allowAnonymous = action.GetCustomAttribute<AllowAnonymousAttribute>();
        Assert.Null(allowAnonymous);

        var authorize = action.GetCustomAttribute<AuthorizeAttribute>()
            ?? action.DeclaringType?.GetCustomAttribute<AuthorizeAttribute>();

        Assert.NotNull(authorize);
        Assert.Equal(policy, authorize!.Policy);
    }

    [Theory]
    [MemberData(nameof(AllowAnonymousEndpoints))]
    public void Endpoint_ShouldBeExplicitAllowAnonymous(MethodInfo action)
    {
        var allowAnonymous = action.GetCustomAttribute<AllowAnonymousAttribute>();
        Assert.NotNull(allowAnonymous);
    }

    /// <summary>
    /// The matrix only guards what it lists, so a whole controller can slip in unchecked. This fails
    /// until every action is accounted for.
    /// </summary>
    [Fact]
    public void EveryControllerAction_ShouldBeCoveredByTheMatrix()
    {
        var covered = PolicyEndpoints()
            .Select(row => (MethodInfo)row[0])
            .Concat(AllowAnonymousEndpoints().Select(row => (MethodInfo)row[0]))
            .ToHashSet();

        var uncovered = typeof(AgendaController).Assembly
            .GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes<HttpMethodAttribute>().Any())
            .Where(method => !covered.Contains(method))
            .Select(method => $"{method.DeclaringType!.Name}.{method.Name}")
            .OrderBy(name => name)
            .ToList();

        var unexpected = uncovered.Except(KnownUnlistedEndpoints).ToList();
        Assert.True(
            unexpected.Count == 0,
            $"These endpoints are not in the authorization baseline: {string.Join(", ", unexpected)}. "
            + "Add a row for each, or extend KnownUnlistedEndpoints if the gap is deliberate.");

        var closed = KnownUnlistedEndpoints.Except(uncovered).ToList();
        Assert.True(
            closed.Count == 0,
            $"These endpoints are now listed and can leave KnownUnlistedEndpoints: {string.Join(", ", closed)}.");
    }

    /// <summary>
    /// Endpoints deliberately left out of the matrix. Empty, and kept so a newly added endpoint has to
    /// be pinned here on purpose rather than by reflex.
    /// </summary>
    private static readonly IReadOnlySet<string> KnownUnlistedEndpoints = new HashSet<string>();

    public static IEnumerable<object[]> PolicyEndpoints()
    {
        yield return Row<Action<AuthController, InviteKurinFounderCommand>>(nameof(AuthController.RegisterKurin), "RequireAdmin");
        yield return Row<Action<AuthController>>(nameof(AuthController.Logout), "RequireUser");
        yield return Row<Action<AuthController, CheckEntityAccessRequest>>(nameof(AuthController.CheckAccess), "RequireUser");
        yield return Row<Action<AuthController>>(nameof(AuthController.GetMfaSetup), "RequireUser");
        yield return Row<Action<AuthController, MfaVerifyRequest>>(nameof(AuthController.EnableMfa), "RequireUser");
        yield return Row<Action<AuthController, MfaRecoveryCodesRequest>>(nameof(AuthController.RotateMfaRecoveryCodes), "RequireUser");
        yield return Row<Action<AuthController>>(nameof(AuthController.GetMfaStatus), "RequireUser");

        yield return Row<Action<UserController>>(nameof(UserController.GetAllUsers), "RequireAdmin");
        yield return Row<Action<UserController>>(nameof(UserController.GetAccountSettings), "RequireUser");
        yield return Row<Action<UserController, UpdateAccountProfileRequest>>(nameof(UserController.UpdateAccountProfile), "RequireUser");
        yield return Row<Action<UserController, ConfirmAccountEmailChangeRequest>>(nameof(UserController.ConfirmAccountEmailChange), "RequireUser");
        yield return Row<Action<UserController, ChangePasswordRequest>>(nameof(UserController.ChangePassword), "RequireUser");
        yield return Row<Action<UserController, ResetMfaRequest>>(nameof(UserController.ResetMfa), "RequireUser");
        yield return Row<Action<UserController, DisableMfaRequest>>(nameof(UserController.DisableMfa), "RequireUser");
        yield return Row<Action<UserController, Guid>>(nameof(UserController.ResetUserMfa), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<UserController, Guid>>(nameof(UserController.DeleteUser), "RequireAdmin");
        yield return Row<Action<UserController, Guid>>(nameof(UserController.SuspendUser), "RequireAdmin");
        yield return Row<Action<UserController, Guid>>(nameof(UserController.RestoreUser), "RequireAdmin");
        yield return Row<Action<UserController, Guid, UserRole>>(nameof(UserController.ChangeUserRole), AuthorizationPolicies.RequireKurinManagement);

        yield return Row<Action<MemberController, Guid, string?>>(nameof(MemberController.GetDossier), "RequireUser");
        yield return Row<Action<MemberController, Guid, string>>(nameof(MemberController.GetDossierFolder), "RequireUser");
        yield return Row<Action<KurinMembershipsController, Guid, string>>(nameof(KurinMembershipsController.FindCandidate), "RequireUser");
        yield return Row<Action<KurinMembershipsController, Guid, JoinKurinRequest>>(nameof(KurinMembershipsController.Join), "RequireUser");
        yield return Row<Action<KurinMembershipsController, Guid>>(nameof(KurinMembershipsController.FormerMembers), "RequireUser");
        yield return Row<Action<KurinMembershipsController, Guid, Guid>>(nameof(KurinMembershipsController.Leave), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipsController, Guid, Guid, MoveToGroupRequest>>(nameof(KurinMembershipsController.MoveToGroup), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid>>(nameof(KurinMembershipRequestsController.MembershipRequests), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid>>(nameof(KurinMembershipRequestsController.FormerStanding), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid>>(nameof(KurinMembershipRequestsController.WaitingMembershipRequests), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid, CreateMembershipRequestRequest>>(nameof(KurinMembershipRequestsController.CreateMembershipRequest), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid, Guid>>(nameof(KurinMembershipRequestsController.ApproveMembershipRequest), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid, Guid>>(nameof(KurinMembershipRequestsController.DeclineMembershipRequest), AuthorizationPolicies.RequireKurinManagement);
        yield return Row<Action<KurinMembershipRequestsController, Guid, Guid>>(nameof(KurinMembershipRequestsController.CancelMembershipRequest), AuthorizationPolicies.RequireKurinManagement);

        // Dues: every action is resource-checked against the гурток; the policy is only "signed in".
        yield return Row<Action<GroupDuesController, Guid>>(nameof(GroupDuesController.Get), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, SetGroupDuesRateRequest>>(nameof(GroupDuesController.SetRate), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid, SetDuesConcessionRequest>>(nameof(GroupDuesController.SetConcession), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid, GrantDuesConcessionRequest>>(nameof(GroupDuesController.GrantConcession), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid, UpdateDuesConcessionGrantRequest>>(nameof(GroupDuesController.UpdateConcessionGrant), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid>>(nameof(GroupDuesController.DeleteConcessionGrant), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, UpsertDuesEntryRequest>>(nameof(GroupDuesController.CreateEntry), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid, UpsertDuesEntryRequest>>(nameof(GroupDuesController.UpdateEntry), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid>>(nameof(GroupDuesController.DeleteEntry), "RequireUser");
        yield return Row<Action<GroupDuesController, Guid, Guid, SetDuesEntryVerifiedRequest>>(nameof(GroupDuesController.SetEntryVerified), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, SetKurinDuesRateRequest>>(nameof(KurinDuesController.SetRate), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, SetKurinDuesSettingsRequest>>(nameof(KurinDuesController.SetSettings), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid>>(nameof(KurinDuesController.Get), "RequireUser");
        yield return Row<Action<MemberDuesController, Guid>>(nameof(MemberDuesController.Get), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid>>(nameof(KurinDuesController.GetReadableGroups), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, SetDuesTransferReceivedRequest>>(nameof(KurinDuesController.SetTransferReceived), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, UpsertDuesEntryRequest>>(nameof(KurinDuesController.CreateEntry), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, UpsertDuesEntryRequest>>(nameof(KurinDuesController.UpdateEntry), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid>>(nameof(KurinDuesController.DeleteEntry), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, SetDuesEntryVerifiedRequest>>(nameof(KurinDuesController.SetEntryVerified), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, SetDuesConcessionRequest>>(nameof(KurinDuesController.SetConcession), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, GrantDuesConcessionRequest>>(nameof(KurinDuesController.GrantConcession), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid, UpdateDuesConcessionGrantRequest>>(nameof(KurinDuesController.UpdateConcessionGrant), "RequireUser");
        yield return Row<Action<KurinDuesController, Guid, Guid>>(nameof(KurinDuesController.DeleteConcessionGrant), "RequireUser");

        // Score: the table is every member's; who scores which гурток is asked per person in the handler.
        yield return Row<Action<KurinScoreController, Guid, ScorePeriodRequest>>(nameof(KurinScoreController.Get), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, ScorePeriodRequest>>(nameof(KurinScoreController.GetGroup), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, string>>(nameof(KurinScoreController.GetSheet), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, string, MarkAttendanceRequest>>(nameof(KurinScoreController.MarkAttendance), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, string, Guid>>(nameof(KurinScoreController.UnmarkAttendance), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, string>>(nameof(KurinScoreController.SetNotHeld), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, string>>(nameof(KurinScoreController.ClearNotHeld), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, UpsertScoreEntryRequest>>(nameof(KurinScoreController.CreateEntry), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, UpsertScoreEntryRequest>>(nameof(KurinScoreController.UpdateEntry), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid>>(nameof(KurinScoreController.DeleteEntry), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid>>(nameof(KurinScoreController.GetSettings), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, SetScoreAlgorithmRequest>>(nameof(KurinScoreController.SetAlgorithm), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, SetScoreRuleRequest>>(nameof(KurinScoreController.SetRule), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, SetScoreAttendanceRateRequest>>(nameof(KurinScoreController.SetAttendanceRate), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, UpsertScoreItemRequest>>(nameof(KurinScoreController.CreateItem), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, UpsertScoreItemRequest>>(nameof(KurinScoreController.UpdateItem), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, UpsertScoreStageRequest>>(nameof(KurinScoreController.CreateStage), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid, UpsertScoreStageRequest>>(nameof(KurinScoreController.UpdateStage), "RequireUser");
        yield return Row<Action<KurinScoreController, Guid, Guid>>(nameof(KurinScoreController.DeleteStage), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, ScorePeriodRequest>>(nameof(PrivateScoreController.Get), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, UpsertPrivateScoreEntryRequest>>(nameof(PrivateScoreController.CreateEntry), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, Guid, UpsertPrivateScoreEntryRequest>>(nameof(PrivateScoreController.UpdateEntry), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, Guid>>(nameof(PrivateScoreController.DeleteEntry), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, UpsertPrivateScoreCriterionRequest>>(nameof(PrivateScoreController.CreateCriterion), "RequireUser");
        yield return Row<Action<PrivateScoreController, Guid, Guid, UpsertPrivateScoreCriterionRequest>>(nameof(PrivateScoreController.UpdateCriterion), "RequireUser");

        // Me: about the caller alone, so signed-in is the whole gate; each kurin's visibility is settled inside.
        yield return Row<Action<MyAgendaController, int>>(nameof(MyAgendaController.GetEvents), "RequireUser");
        yield return Row<Action<MyAgendaController, Guid, SetMyEventResponseRequest>>(nameof(MyAgendaController.SetEventResponse), "RequireUser");
        yield return Row<Action<MyAgendaController>>(nameof(MyAgendaController.GetTasks), "RequireUser");
        yield return Row<Action<MyGrowthController>>(nameof(MyGrowthController.GetGrowth), "RequireUser");
        yield return Row<Action<MyDuesController>>(nameof(MyDuesController.GetDues), "RequireUser");
        yield return Row<Action<MyScoreController>>(nameof(MyScoreController.GetScore), "RequireUser");
        yield return Row<Action<MyDutiesController>>(nameof(MyDutiesController.GetDuties), "RequireUser");
        yield return Row<Action<MyDutiesController>>(nameof(MyDutiesController.GetDutiesBoard), "RequireUser");
        yield return Row<Action<MyDutiesController, DismissDutyRequest>>(nameof(MyDutiesController.DismissDuty), "RequireUser");
        yield return Row<Action<MyDutiesController, string?>>(nameof(MyDutiesController.RestoreDuties), "RequireUser");
        yield return Row<Action<MyGroupsController>>(nameof(MyGroupsController.GetGroups), "RequireUser");
        yield return Row<Action<MyCalendarFeedController>>(nameof(MyCalendarFeedController.GetCalendarFeed), "RequireUser");
        yield return Row<Action<MyCalendarFeedController, CalendarFeedOptionsRequest>>(nameof(MyCalendarFeedController.IssueCalendarFeed), "RequireUser");
        yield return Endpoint<MyCardController>(nameof(MyCardController.GetCard), "RequireUser");
        yield return Row<Action<MyCardController, CardFieldsRequest>>(nameof(MyCardController.SetCardFields), "RequireUser");
        yield return Endpoint<MyCardController>(nameof(MyCardController.IssueCardLink), "RequireUser");
        yield return Endpoint<MyCardController>(nameof(MyCardController.DisableCardLink), "RequireUser");
        yield return Endpoint<MyCardController>(nameof(MyCardController.GetCardCheckCode), "RequireUser");
        yield return Endpoint<MyCardController>(nameof(MyCardController.GetTransferCode), "RequireUser");
        yield return Endpoint<MyInvitationsController>(nameof(MyInvitationsController.GetInvitations), "RequireUser");
        yield return Endpoint<MyInvitationsController>(nameof(MyInvitationsController.AnswerInvitation), "RequireUser");
        yield return Row<Action<MyCalendarFeedController, CalendarFeedOptionsRequest>>(nameof(MyCalendarFeedController.UpdateCalendarFeed), "RequireUser");
        yield return Row<Action<MyCalendarFeedController>>(nameof(MyCalendarFeedController.DisableCalendarFeed), "RequireUser");
        yield return Row<Action<MemberController, Guid>>(nameof(MemberController.GetByKey), "RequireUser");
        yield return Row<Action<MemberController, UpsertMemberRequest, CancellationToken>>(nameof(MemberController.Create), "RequireUser");
        yield return Row<Action<MemberController, Guid, UpsertMemberRequest, CancellationToken>>(nameof(MemberController.Update), "RequireUser");
        yield return Row<Action<MemberController, Guid>>(nameof(MemberController.Delete), "RequireUser");

        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.GetByKey), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.Exists), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.GetAll), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.GetAllByQuery), "RequireUser");
        yield return Row<Action<GroupController, CreateGroupRequest>>(nameof(GroupController.Create), "RequireUser");
        yield return Row<Action<GroupController, Guid, UpdateGroupRequest>>(nameof(GroupController.Update), "RequireUser");
        yield return Row<Action<GroupController, Guid, UploadImageRequest, CancellationToken>>(nameof(GroupController.UploadSilhouette), "RequireUser");
        yield return Row<Action<GroupController, Guid, CancellationToken>>(nameof(GroupController.DeleteSilhouette), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.Delete), "RequireUser");
        yield return Row<Action<GroupController, Guid, CancellationToken>>(nameof(GroupController.GetProbeEditions), "RequireUser");
        yield return Row<Action<GroupController, Guid, SetGroupProbeEditionRequest>>(nameof(GroupController.SetProbeEdition), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.GetMentors), "RequireUser");
        yield return Row<Action<GroupController, Guid>>(nameof(GroupController.GetKurinMentorAssignments), "RequireUser");

        yield return Row<Action<KurinController, Guid>>(nameof(KurinController.GetByKey), "RequireUser");
        yield return Row<Action<KurinController>>(nameof(KurinController.GetAll), "RequireAdmin");
        yield return Row<Action<KurinController, CreateKurinRequest>>(nameof(KurinController.Create), "RequireAdmin");
        yield return Row<Action<KurinController, Guid>>(nameof(KurinController.GetProfile), "RequireUser");
        yield return Row<Action<KurinController, Guid, SetKurinKraiRequest>>(nameof(KurinController.SetKrai), "RequireAdmin");
        yield return Row<Action<KurinBranchRequestsController, Guid, CancellationToken>>(nameof(KurinBranchRequestsController.GetBranchRequest), "RequireUser");
        yield return Row<Action<KurinBranchRequestsController, Guid, SubmitKurinBranchRequest, CancellationToken>>(nameof(KurinBranchRequestsController.SubmitBranchRequest), "RequireUser");
        yield return Row<Action<KurinBranchRequestsController, CancellationToken>>(nameof(KurinBranchRequestsController.GetBranchRequests), "RequireAdmin");
        yield return Row<Action<KurinBranchRequestsController, Guid, CancellationToken>>(nameof(KurinBranchRequestsController.ApproveBranchRequest), "RequireAdmin");
        yield return Row<Action<KurinBranchRequestsController, Guid, CancellationToken>>(nameof(KurinBranchRequestsController.RejectBranchRequest), "RequireAdmin");
        yield return Row<Action<KurinEmblemController, Guid, UploadImageRequest, CancellationToken>>(nameof(KurinEmblemController.UploadEmblem), "RequireUser");
        yield return Row<Action<KurinEmblemController, Guid, CancellationToken>>(nameof(KurinEmblemController.DeleteEmblem), "RequireUser");
        yield return Row<Action<KurinSettingsController, Guid>>(nameof(KurinSettingsController.GetCardFields), "RequireUser");
        yield return Row<Action<KurinSettingsController, Guid, SetKurinCardFieldsRequest>>(nameof(KurinSettingsController.SetCardFields), "RequireUser");
        yield return Endpoint<KurinSettingsController>(nameof(KurinSettingsController.GetProbeEditions), "RequireUser");
        yield return Endpoint<KurinSettingsController>(nameof(KurinSettingsController.GetAccessPolicy), "RequireUser");
        yield return Endpoint<KurinSettingsController>(nameof(KurinSettingsController.GetCardSharing), "RequireUser");
        yield return Endpoint<KurinSettingsController>(nameof(KurinSettingsController.SetCardSharing), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinSettingsController>(nameof(KurinSettingsController.SetAccessPolicy), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.GetTags), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.CreateTag), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.UpdateTag), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.DeleteTag), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.SetTagMembers), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.SetMemberTags), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.GetTagSettings), "RequireUser");
        yield return Endpoint<KurinTagsController>(nameof(KurinTagsController.SetTagSettings), "RequireUser");

        yield return Row<Action<KraiController>>(nameof(KraiController.GetAll), "RequireAdmin");
        yield return Row<Action<KraiController, CreateKraiRequest>>(nameof(KraiController.Create), "RequireAdmin");
        yield return Row<Action<KraiController, string, RenameKraiRequest>>(nameof(KraiController.Rename), "RequireAdmin");
        yield return Row<Action<KraiController, string>>(nameof(KraiController.GetProfile), "RequireAdmin");
        yield return Row<Action<KraiController, string, SaveKraiProfileRequest>>(nameof(KraiController.SaveProfile), "RequireAdmin");
        yield return Row<Action<KraiController, string>>(nameof(KraiController.GetProfileRevisions), "RequireAdmin");
        yield return Row<Action<KraiController, string, int>>(nameof(KraiController.RestoreProfileRevision), "RequireAdmin");
        yield return Row<Action<KraiController, string, int?, int?>>(nameof(KraiController.GetConcessionReport), "RequireAdmin");
        yield return Row<Action<KurinController, Guid, UpdateKurinRequest>>(nameof(KurinController.Upsert), "RequireUser");
        yield return Row<Action<KurinController, Guid>>(nameof(KurinController.Delete), "RequireUser");

        yield return Row<Action<LeadershipController, string, Guid, CancellationToken>>(nameof(LeadershipController.GetLeadershipByType), "RequireUser");
        yield return Row<Action<LeadershipController, Guid>>(nameof(LeadershipController.GetLeadershipByKey), "RequireUser");
        yield return Row<Action<LeadershipController, UpsertLeadershipRequest>>(nameof(LeadershipController.CreateLeadership), "RequireUser");
        yield return Row<Action<LeadershipController, Guid, UpsertLeadershipRequest>>(nameof(LeadershipController.UpdateLeadership), "RequireUser");
        yield return Row<Action<LeadershipController, Guid>>(nameof(LeadershipController.GetLeadershipHistories), "RequireUser");
        yield return Row<Action<LeadershipController, Guid>>(nameof(LeadershipController.GetKurinKvMembers), "RequireUser");

        yield return Row<Action<PlanningController, CreatePlanningSessionCommand>>(nameof(PlanningController.CreatePlanningSession), "RequirePlanningAuthor");
        yield return Row<Action<PlanningController, Guid>>(nameof(PlanningController.GetPlanningSessionByKey), "RequireUser");
        yield return Row<Action<PlanningController, Guid>>(nameof(PlanningController.GetPlanningSessions), "RequireUser");
        yield return Row<Action<PlanningController, Guid>>(nameof(PlanningController.DeletePlanningSession), "RequireUser");

        yield return Row<Action<BadgesCatalogController>>(nameof(BadgesCatalogController.GetMetadata), "RequireUser");
        yield return Row<Action<BadgesCatalogController, int>>(nameof(BadgesCatalogController.GetAll), "RequireUser");
        yield return Row<Action<BadgesCatalogController, string>>(nameof(BadgesCatalogController.GetById), "RequireUser");
        yield return Row<Action<HonoursCatalogController>>(nameof(HonoursCatalogController.GetAll), "RequireUser");
        yield return Row<Action<MyAwardsController, PinMyAwardCommand>>(nameof(MyAwardsController.Pin), "RequireUser");
        yield return Row<Action<MyLifeController>>(nameof(MyLifeController.GetEntries), "RequireUser");
        yield return Row<Action<MyLifeController, SaveLifeEntryRequest>>(nameof(MyLifeController.AddEntry), "RequireUser");
        yield return Row<Action<MyLifeController, Guid, SaveLifeEntryRequest>>(nameof(MyLifeController.UpdateEntry), "RequireUser");
        yield return Row<Action<MyLifeController, Guid>>(nameof(MyLifeController.DeleteEntry), "RequireUser");
        yield return Row<Action<MyLifeController, string?, CancellationToken>>(nameof(MyLifeController.ExportPdf), "RequireUser");

        yield return Row<Action<ProbesCatalogController>>(nameof(ProbesCatalogController.GetAll), "RequireUser");
        yield return Row<Action<ProbesCatalogController, string>>(nameof(ProbesCatalogController.GetGroupedById), "RequireUser");

        yield return Row<Action<KurinCatalogController, Guid>>(nameof(KurinCatalogController.GetBadges), "RequireUser");

        yield return Row<Action<MemberProgressController, Guid>>(nameof(MemberProgressController.GetBadgeProgresses), "RequireUser");
        yield return Row<Action<MemberProgressController, Guid>>(nameof(MemberProgressController.GetProbeLine), "RequireUser");
        yield return Row<Action<MemberProgressController, Guid, string, SubmitBadgeProgressRequest>>(nameof(MemberProgressController.SubmitBadgeProgress), "RequireUser");
        yield return Row<Action<MemberProgressController, Guid, string, ReviewBadgeProgressRequest>>(nameof(MemberProgressController.ReviewBadgeProgress), AuthorizationPolicies.RequireUser);
        yield return Row<Action<MemberProgressController, Guid, string>>(nameof(MemberProgressController.GetProbeProgress), "RequireUser");
        yield return Row<Action<MemberProgressController, Guid, string, UpdateProbeProgressStatusRequest>>(nameof(MemberProgressController.UpdateProbeProgressStatus), "RequireUser");

        // Agenda reads are open to the kurin; whom an item may be assigned to is the kurin's policy, asked
        // per target by the handler, while editing or dropping one is settled per item by
        // ResourceAuthorize (author, or the Виховник it targets).
        yield return Row<Action<AgendaController, Guid, DateTime?, DateTime?, bool>>(nameof(AgendaController.GetCalendar), "RequireUser");
        yield return Row<Action<AgendaController, Guid, string?, AgendaTargetType?, Guid?, bool, AgendaBoardSort, AgendaItemStatus?, int, int>>(nameof(AgendaController.GetBoard), "RequireUser");
        yield return Row<Action<AgendaController, Guid, string?, int, int>>(nameof(AgendaController.GetArchive), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.GetArchivePolicy), "RequireUser");
        yield return Row<Action<AgendaController, Guid, AgendaArchivePolicyDto>>(nameof(AgendaController.SetArchivePolicy), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.GetItem), "RequireUser");
        yield return Row<Action<AgendaController, Guid, SetAgendaArchivedRequest>>(nameof(AgendaController.SetArchived), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.GetAssignTargets), "RequireUser");
        yield return Row<Action<AgendaController, CreateAgendaItemCommand>>(nameof(AgendaController.Create), "RequireUser");
        yield return Row<Action<AgendaController, Guid, UpdateAgendaItemCommand>>(nameof(AgendaController.Update), "RequireUser");
        yield return Row<Action<AgendaController, Guid, ChangeAgendaStatusRequest>>(nameof(AgendaController.ChangeStatus), "RequireUser");
        yield return Row<Action<AgendaController, Guid, Guid, ChangeAgendaTargetStatusRequest>>(nameof(AgendaController.ChangeTargetStatus), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.Delete), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.GetCategories), "RequireUser");
        yield return Row<Action<AgendaController, Guid>>(nameof(AgendaController.GetCategoriesForManagement), "RequireUser");
        yield return Row<Action<AgendaController, UpsertAgendaCategoryCommand>>(nameof(AgendaController.UpsertCategory), "RequireUser");
        yield return Row<Action<AgendaController, Guid, UpsertAgendaCategoryCommand>>(nameof(AgendaController.UpdateCategory), "RequireUser");
        yield return Row<Action<AgendaController, Guid, Guid>>(nameof(AgendaController.DeleteCategory), "RequireUser");
        yield return Row<Action<AgendaController, Guid, DateTime?>>(nameof(AgendaController.GetResponses), "RequireUser");
        yield return Row<Action<AgendaController, Guid, SetAgendaResponseRequest>>(nameof(AgendaController.SetResponse), "RequireUser");

        yield return Endpoint<AuthController>(nameof(AuthController.SetKurinScope), "RequireUser");
        yield return Endpoint<AuthController>(nameof(AuthController.GetKurinScopeOptions), "RequireUser");
        yield return Endpoint<GroupController>(nameof(GroupController.AssignMentor), "RequireUser");
        yield return Endpoint<GroupController>(nameof(GroupController.RevokeMentor), "RequireUser");
        yield return Endpoint<GroupController>(nameof(GroupController.GetKurinMentorCandidates), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinController>(nameof(KurinController.ExportReportPdf), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.ExportRegistry), AuthorizationPolicies.RequireGroupLeadership);
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.PreviewRosterImport), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.GetRosterImportTemplate), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.ImportRoster), AuthorizationPolicies.RequireKurinManagement);
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.GetAllByGroup), "RequireUser");
        yield return Endpoint<KurinRosterController>(nameof(KurinRosterController.GetAllByKurin), "RequireUser");
        yield return Endpoint<DevToolsController>(nameof(DevToolsController.Impersonate), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<DevToolsController>(nameof(DevToolsController.ImpersonateMember), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<FeedbackController>(nameof(FeedbackController.ReportProblem), AuthorizationPolicies.RequireUser);
        yield return Endpoint<FeedbackController>(nameof(FeedbackController.UploadScreenshot), AuthorizationPolicies.RequireUser);
        yield return Endpoint<PhoneAppController>(nameof(PhoneAppController.GetInstallCode), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinController>(nameof(KurinController.GetBadgeReviewQueue), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinJournalController>(nameof(KurinJournalController.Get), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.Get), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.CorrectOffice), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.CorrectMembership), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.EnterDangerZone), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.EndDangerZone), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.DeleteOffice), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.DeleteMembership), AuthorizationPolicies.RequireUser);
        yield return Endpoint<KurinArchiveController>(nameof(KurinArchiveController.DeleteGroup), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberAwardsController>(nameof(MemberAwardsController.DeleteAward), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberAwardsController>(nameof(MemberAwardsController.ReviewAward), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberAwardsController>(nameof(MemberAwardsController.UpsertAward), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberLevelsController>(nameof(MemberLevelsController.Confirm), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberLevelsController>(nameof(MemberLevelsController.Reject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberController>(nameof(MemberController.CreateByKurin), "RequireUser");
        yield return Endpoint<MemberController>(nameof(MemberController.GetAbilities), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberController>(nameof(MemberController.ResendInvitation), AuthorizationPolicies.RequireGroupLeadership);
        yield return Endpoint<MemberController>(nameof(MemberController.ResetProfileVerification), AuthorizationPolicies.RequireGroupLeadership);
        yield return Endpoint<MemberController>(nameof(MemberController.VerifyProfile), AuthorizationPolicies.RequireGroupLeadership);
        yield return Endpoint<MemberProgressController>(nameof(MemberProgressController.SignProbePoint), "RequireUser");
        yield return Endpoint<MemberProgressController>(nameof(MemberProgressController.UnsignProbePoint), "RequireUser");
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.GetThirdProbe), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.SaveFile), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.ConfirmReflection), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UnconfirmReflection), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.SetStages), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.GetThirdProbers), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UploadCertificate), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.DeleteCertificate), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.AddProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UpdateProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.DeleteProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.SwapSpare), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.ApproveProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UnapproveProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.CompleteProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UncompleteProject), AuthorizationPolicies.RequireUser);
        yield return Endpoint<ThirdProbeController>(nameof(ThirdProbeController.UploadImage), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MemberWarningsController>(nameof(MemberWarningsController.AssignWarning), "RequireUser");
        yield return Endpoint<MemberWarningsController>(nameof(MemberWarningsController.CancelWarning), "RequireUser");
        yield return Endpoint<MemberWarningsController>(nameof(MemberWarningsController.GetWarnings), AuthorizationPolicies.RequireUser);
        yield return Endpoint<MigrationController>(nameof(MigrationController.GetPreflightReport), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.GetInbox), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.GetUnreadCount), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.MarkAllAsRead), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.MarkAsRead), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.GetPushPublicKey), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.SubscribeToPush), AuthorizationPolicies.RequireUser);
        yield return Endpoint<NotificationsController>(nameof(NotificationsController.UnsubscribeFromPush), AuthorizationPolicies.RequireUser);
        yield return Endpoint<OnboardingController>(nameof(OnboardingController.ApproveWaitlistEntry), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<OnboardingController>(nameof(OnboardingController.GetWaitlistEntries), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<OnboardingController>(nameof(OnboardingController.RejectWaitlistEntry), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<OnboardingController>(nameof(OnboardingController.ResendInvitation), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<SettingsController>(nameof(SettingsController.GetSettings), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<SettingsController>(nameof(SettingsController.UpdateSetting), AuthorizationPolicies.RequireAdmin);
        yield return Endpoint<UserController>(nameof(UserController.GetTileLayouts), AuthorizationPolicies.RequireUser);
        yield return Endpoint<UserController>(nameof(UserController.ResetTileLayout), AuthorizationPolicies.RequireUser);
        yield return Endpoint<UserController>(nameof(UserController.SaveTileLayout), AuthorizationPolicies.RequireUser);
    }

    public static IEnumerable<object[]> AllowAnonymousEndpoints()
    {
        yield return Row<Action<AuthController, LoginUserRequest, bool>>(nameof(AuthController.Login));
        yield return Row<Action<DevToolsController, ReturnFromImpersonationRequest>>(nameof(DevToolsController.Return));
        yield return Row<Action<AuthController>>(nameof(AuthController.Refresh));
        yield return Row<Action<AuthController, MfaLoginRequest, bool>>(nameof(AuthController.VerifyMfaLogin));
        yield return AnonymousEndpoint<AuthController>(nameof(AuthController.GetSavedAccounts));
        yield return AnonymousEndpoint<AuthController>(nameof(AuthController.SwitchAccount));

        yield return AnonymousEndpoint<AuthController>(nameof(AuthController.LoadTestLogin));
        yield return AnonymousEndpoint<DemoController>(nameof(DemoController.Enter));
        yield return AnonymousEndpoint<E2ETestController>(nameof(E2ETestController.GetLatestInvitationByEmail));
        yield return AnonymousEndpoint<E2ETestController>(nameof(E2ETestController.Reset));
        yield return AnonymousEndpoint<MemberAwardsController>(nameof(MemberAwardsController.GetAwardImage));
        yield return AnonymousEndpoint<CalendarFeedController>(nameof(CalendarFeedController.GetFeed));
        yield return AnonymousEndpoint<PublicCardController>(nameof(PublicCardController.Checked));
        yield return AnonymousEndpoint<PublicCardController>(nameof(PublicCardController.Linked));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.ActivateAccount));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.RequestPasswordReset));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.ResendInvitationByEmail));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.ResetPassword));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.SubmitWaitlistRegistration));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.GetKurinNumberRange));
        // Codes and names only, for the join form; the admin list with kurin counts stays behind RequireAdmin.
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.GetKraiNames));
        yield return AnonymousEndpoint<OnboardingController>(nameof(OnboardingController.ValidateInvitationToken));
        yield return AnonymousEndpoint<SetupController>(nameof(SetupController.GetStatus));
        yield return AnonymousEndpoint<SetupController>(nameof(SetupController.Initialize));
    }

    private static object[] Row<TDelegate>(string methodName)
    {
        var action = ResolveMethod<TDelegate>(methodName);
        return [action];
    }

    private static object[] Row<TDelegate>(string methodName, string policy)
    {
        var action = ResolveMethod<TDelegate>(methodName);
        return [action, policy];
    }

    /// <summary>
    /// A row for an action whose name is unique on its controller. The delegate form below stays for the
    /// handful that are overloaded.
    /// </summary>
    private static object[] Endpoint<TController>(string methodName, string policy)
    {
        return [ResolveUnique<TController>(methodName), policy];
    }

    private static object[] AnonymousEndpoint<TController>(string methodName)
    {
        return [ResolveUnique<TController>(methodName)];
    }

    private static MethodInfo ResolveUnique<TController>(string methodName)
    {
        var candidates = typeof(TController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.Name == methodName)
            .ToArray();

        return candidates.Length switch
        {
            1 => candidates[0],
            0 => throw new InvalidOperationException($"{typeof(TController).Name} has no action '{methodName}'."),
            _ => throw new InvalidOperationException(
                $"{typeof(TController).Name}.{methodName} is overloaded; use the delegate form to pick one.")
        };
    }

    private static MethodInfo ResolveMethod<TDelegate>(string methodName)
    {
        var invoke = typeof(TDelegate).GetMethod("Invoke")!;
        var parameters = invoke.GetParameters();

        if (parameters.Length == 0)
        {
            throw new InvalidOperationException("Delegate must include controller parameter.");
        }

        var controllerType = parameters[0].ParameterType;
        var actionParameterTypes = parameters.Skip(1).Select(p => p.ParameterType).ToArray();

        var method = controllerType.GetMethod(methodName, actionParameterTypes);
        return method ?? throw new InvalidOperationException(
            $"Unable to resolve method '{controllerType.Name}.{methodName}({string.Join(",", actionParameterTypes.Select(t => t.Name))})'.");
    }
}
