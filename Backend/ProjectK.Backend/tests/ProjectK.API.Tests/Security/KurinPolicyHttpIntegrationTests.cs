using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ProjectK.API.Controllers.ProbesAndBadgesModule;
using ProjectK.API.Hosting;
using ProjectK.API.Security;
using ProjectK.API.Tests.TestHelpers;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Kurin;
using ProjectK.BusinessLogic.Modules.ProbesAndBadgesModule.Features.Probe;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.ProbesAndBadgesModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.MemberModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;
using ProjectK.Common.Models.Shared;
using ProjectK.Common.Rules.IdentityModule;

namespace ProjectK.API.Tests.Security;

/// <summary>
/// The kurin's policy decides at the endpoint, through the real provider and its cache: a cell
/// saved in the settings is met by the very next request, with the same token.
/// </summary>
public class KurinPolicyHttpIntegrationTests
{
    private static readonly string Vykhovnyk = SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Vykhovnyk);

    [Fact]
    public async Task Unsigning_ShouldBeRefused_WhenTheKurinKeepsUnsignProbe_WhileSigningStillWorks()
    {
        await using var host = await PolicyTestHost.StartAsync(Vykhovnyk);
        await host.SaveAsync(KurinCapability.UnsignProbe, PolicyAudience.Vykhovnyk, CapabilityScope.None);

        var unsign = await host.PutAsync($"/api/member/{host.MemberKey}/probes/probe-1/points/p-1/unsign");
        var sign = await host.PutAsync($"/api/member/{host.MemberKey}/probes/probe-1/points/p-1/sign");

        Assert.Equal(HttpStatusCode.Forbidden, unsign.StatusCode);
        Assert.Equal(HttpStatusCode.OK, sign.StatusCode);
    }

    [Fact]
    public async Task APolicySaved_ShouldBeMetByTheNextRequest_WithTheSameToken()
    {
        await using var host = await PolicyTestHost.StartAsync(Vykhovnyk);
        var route = $"/api/member/{host.MemberKey}/probes/probe-1/points/p-1/unsign";

        var before = await host.PutAsync(route);

        // Written behind the provider's back the change waits for the cache; saved the way the
        // settings page saves it, it drops the cache and is met at once.
        host.Kurin.AccessPolicy = PolicyOf(KurinCapability.UnsignProbe, PolicyAudience.Vykhovnyk, CapabilityScope.None).Write();
        var cached = await host.PutAsync(route);
        await host.SaveAsync(KurinCapability.UnsignProbe, PolicyAudience.Vykhovnyk, CapabilityScope.None);
        var after = await host.PutAsync(route);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.OK, cached.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
    }

    [Fact]
    public async Task APolicyGivingMore_ShouldOpenTheEndpoint_ToAnOfficeTheStaticMapLeavesOut()
    {
        var hurtkovyy = SystemRoleRules.ForOffice(LeadershipType.Group, OfficeRole.Hurtkoviy);
        await using var host = await PolicyTestHost.StartAsync(hurtkovyy);
        var route = $"/api/member/{host.MemberKey}/probes/probe-1/points/p-1/sign";

        var before = await host.PutAsync(route);
        await host.SaveAsync(KurinCapability.SignProbe, PolicyAudience.Hurtkovyy, CapabilityScope.OwnGroup);
        var after = await host.PutAsync(route);

        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    private static KurinCapabilitiesModel PolicyOf(KurinCapability capability, PolicyAudience audience, CapabilityScope reach) =>
        KurinCapabilitiesModel.FromMatrix(Matrix(capability, audience, reach));

    private static Dictionary<string, IReadOnlyDictionary<string, string?>> Matrix(
        KurinCapability capability, PolicyAudience audience, CapabilityScope reach) =>
        new() { [capability.ToString()] = new Dictionary<string, string?> { [audience.ToString()] = reach.ToString() } };

    private sealed class PolicyTestHost : IAsyncDisposable
    {
        private readonly WebApplication _app;

        private PolicyTestHost(WebApplication app, Kurin kurin, Guid memberKey)
        {
            _app = app;
            Kurin = kurin;
            MemberKey = memberKey;
            Client = app.GetTestClient();
        }

        public HttpClient Client { get; }

        public Kurin Kurin { get; }

        public Guid MemberKey { get; }

        public Task<HttpResponseMessage> PutAsync(string route) =>
            Client.PutAsync(route, new StringContent("{}", Encoding.UTF8, "application/json"));

        /// <summary>Saves one cell the way «Права й видимість» does, through the real command.</summary>
        public async Task SaveAsync(KurinCapability capability, PolicyAudience audience, CapabilityScope reach)
        {
            using var scope = _app.Services.CreateScope();
            var handler = new SetKurinCapabilitiesCommandHandler(
                scope.ServiceProvider.GetRequiredService<IUnitOfWork>(),
                scope.ServiceProvider.GetRequiredService<IIdentityModule>(),
                new Mock<IJournalModule>().Object);
            var result = await handler.Handle(
                new SetKurinCapabilitiesCommand(Kurin.KurinKey, Matrix(capability, audience, reach)), CancellationToken.None);
            Assert.Equal(ResultType.Success, result.Type);
        }

        public static async Task<PolicyTestHost> StartAsync(string role)
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
            builder.WebHost.UseTestServer();
            builder.Services.AddHttpContextAccessor();

            var kurin = new Kurin(1);
            var groupKey = Guid.NewGuid();
            var memberKey = Guid.NewGuid();
            builder.Services.AddSingleton(new PolicyAuthState(role, Guid.NewGuid(), kurin.KurinKey));

            builder.Services
                .AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = PolicyAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = PolicyAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, PolicyAuthHandler>(PolicyAuthHandler.SchemeName, _ => { });
            builder.Services.AddAuthorization(options => options.AddProjectPolicies());

            var scopeReader = ScopeFacts.Repository();
            scopeReader
                .Setup(x => x.GetScopeAsync(ResourceType.Member, memberKey, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ResourceScopeModel(kurin.KurinKey, groupKey, Guid.NewGuid()));
            scopeReader
                .Setup(x => x.GetLedGroupSourcesAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ScopeFacts.Leading(new[] { groupKey }));

            var kurins = new Mock<IKurinRepository>();
            kurins.Setup(x => x.GetByKeyAsync(kurin.KurinKey, It.IsAny<CancellationToken>())).ReturnsAsync(kurin);
            var unitOfWork = new Mock<IUnitOfWork>();
            unitOfWork.SetupGet(x => x.Kurins).Returns(kurins.Object);
            unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);

            var mediator = new Mock<IMediator>();
            mediator
                .Setup(x => x.Send(It.IsAny<UpdateProbePointSignatureCommand>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new ServiceResult<ProbeProgressDto>(
                    ResultType.Success,
                    ProgressDtos.Probe(memberKey, kurin.KurinKey, "probe-1")));

            unitOfWork.SetupGet(x => x.ResourceScopes).Returns(scopeReader.Object);
            builder.Services.AddSingleton(unitOfWork.Object);
            builder.Services.AddSingleton(mediator.Object);
            builder.Services.AddScoped<ICurrentUserContext, CurrentUserContextService>();
            builder.Services.AddScoped<IResourcePermissionService, ResourcePermissionService>();
            builder.Services.AddScoped<ICurrentPermissionsService, CurrentPermissionsService>();
            builder.Services.AddScoped<IKurinCapabilitiesService, KurinCapabilitiesService>();
            builder.Services.AddSingleton<IPermissionChangeService, PermissionChangeService>();
            builder.Services.AddScoped<IIdentityModule, ProjectK.BusinessLogic.Modules.IdentityModule.IdentityModule>();
            builder.Services.AddScoped(typeof(Lazy<>), typeof(ProjectK.BusinessLogic.Shared.Services.LazyService<>));
            builder.Services.AddMemoryCache();
            builder.Services.AddSingleton<IBackendCacheService, MemoryBackendCacheService>();
            builder.Services.AddControllers().AddApplicationPart(typeof(MemberProgressController).Assembly);

            var app = builder.Build();
            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();

            await app.StartAsync();
            return new PolicyTestHost(app, kurin, memberKey);
        }

        public async ValueTask DisposeAsync()
        {
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }

    private sealed record PolicyAuthState(string Role, Guid UserId, Guid KurinKey);

    private sealed class PolicyAuthHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        PolicyAuthState authState)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        public const string SchemeName = "KurinPolicyTest";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, authState.UserId.ToString()),
                new("sub", authState.UserId.ToString()),
                new("kurinKey", authState.KurinKey.ToString()),
                new(ClaimTypes.Role, SystemRoleRules.Member),
                new(ClaimTypes.Role, authState.Role)
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        protected override Task HandleForbiddenAsync(AuthenticationProperties properties)
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
    }
}
