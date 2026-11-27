using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Moq;
using ProjectK.API.Middleware;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.BusinessLogic.Modules.KurinModule.Features.Leadership;
using ProjectK.BusinessLogic.Shared.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Contracts.JournalModule;
using ProjectK.Common.Contracts.KurinModule;
using ProjectK.Common.Contracts.MemberModule;
using ProjectK.Common.Contracts.Shared;
using ProjectK.Common.Dtos.KurinModule;
using ProjectK.Common.Dtos.KurinModule.Requests;
using ProjectK.Common.Dtos.MemberModule;
using ProjectK.Common.Entities.KurinModule;
using ProjectK.Common.Enums.KurinModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.MemberModule;
using ProjectK.Common.Rules.IdentityModule;
using ProjectK.Infrastructure.Integrations.Jwt;

namespace ProjectK.API.Tests.Security;

/// <summary>
/// An office changed, and the people it changed for hear about it on their very next request:
/// tokens from <see cref="JwtService"/>, read by the real bearer handler, judged by the middleware
/// against marks the real leadership handler left.
/// </summary>
public class AccessStaleHeaderHttpTests
{
    private const string Key = "unit-test-signing-key-that-is-long-enough-for-hmac-sha256";
    private const string Issuer = "lileyka-tests";
    private const string Audience = "lileyka";

    [Fact]
    public async Task AfterAnOfficeChanges_OnlyItsHoldersAreToldTheirTokenIsStale()
    {
        await using var host = await StaleHost.StartAsync();
        var seated = Guid.NewGuid();
        var bystander = Guid.NewGuid();
        var seatedToken = MintedAMinuteAgo(seated);
        var bystanderToken = MintedAMinuteAgo(bystander);

        var before = await host.GetAsync(seatedToken);
        await SeatAsync(host.Signal, memberUserKey: seated);
        var seatedAfter = await host.GetAsync(seatedToken);
        var bystanderAfter = await host.GetAsync(bystanderToken);
        var refreshed = await host.GetAsync(MintedNow(seated));

        Assert.False(before.Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
        Assert.Equal("1", Assert.Single(seatedAfter.Headers.GetValues(AccessStaleHeaderMiddleware.HeaderName)));
        Assert.False(bystanderAfter.Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
        Assert.False(refreshed.Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
    }

    [Fact]
    public async Task AfterAKurinPolicyIsSaved_EveryTokenOfThatKurinIsStale()
    {
        await using var host = await StaleHost.StartAsync();
        var kurin = Guid.NewGuid();
        var inKurin = MintedAMinuteAgo(Guid.NewGuid(), kurin);
        var elsewhere = MintedAMinuteAgo(Guid.NewGuid(), Guid.NewGuid());

        host.Signal.MarkKurin(kurin);

        Assert.True((await host.GetAsync(inKurin)).Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
        Assert.False((await host.GetAsync(elsewhere)).Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
    }

    [Fact]
    public async Task AnAnonymousRequest_IsNeverMarked()
    {
        await using var host = await StaleHost.StartAsync();
        host.Signal.MarkUser(Guid.NewGuid());

        var response = await host.GetAsync(token: null);

        Assert.False(response.Headers.Contains(AccessStaleHeaderMiddleware.HeaderName));
    }

    /// <summary>Seats the member behind <paramref name="memberUserKey"/> as курінний, through the real handler.</summary>
    private static async Task SeatAsync(IIdentityModule signal, Guid memberUserKey)
    {
        var memberKey = Guid.NewGuid();
        var kurinKey = Guid.NewGuid();
        var leadership = new Leadership { LeadershipKey = Guid.NewGuid(), Type = LeadershipType.Kurin, KurinKey = kurinKey };

        var leaderships = new Mock<ILeadershipRepository>();
        leaderships.Setup(r => r.GetByKeyAsync(leadership.LeadershipKey, It.IsAny<CancellationToken>())).ReturnsAsync(leadership);
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(u => u.Leaderships).Returns(leaderships.Object);
        unitOfWork.SetupGet(u => u.Kurins).Returns(Mock.Of<ProjectK.Common.Contracts.KurinModule.IKurinRepository>());
        unitOfWork.Setup(u => u.SaveChangesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(1);


        var assigner = new Mock<ICurrentUserContext>();
        assigner.SetupGet(c => c.Roles).Returns([SystemRoleRules.ForOffice(LeadershipType.KV, OfficeRole.Zvyazkovyi)]);

        var members = new Mock<IMemberModule>();
        members.Setup(m => m.GetByKeysAsync(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new MemberSummaryModel(memberKey, memberUserKey, "A", "B", "a@example.com", null)]);

        var handler = new UpsertLeadershipCommandHandler(
            unitOfWork.Object, assigner.Object, members.Object, new Mock<IBackendCacheService>().Object, signal, new Mock<IJournalModule>().Object);
        var request = new UpsertLeadershipRequest
        {
            Type = "kurin",
            EntityKey = kurinKey,
            LeadershipHistories =
            [
                new OfficeMemberDto
                {
                    Role = OfficeRole.Kurinnuy.ToString(),
                    Member = new MemberLookupDto { MemberKey = memberKey, FirstName = "A", LastName = "B" }
                }
            ]
        };

        var result = await handler.Handle(new UpsertLeadershipCommand(request, leadership.LeadershipKey), CancellationToken.None);
        Assert.Equal(ResultType.Success, result.Type);
    }

    private static string MintedAMinuteAgo(Guid userKey, Guid? kurinKey = null) =>
        Jwt(new StoppedClock(DateTimeOffset.UtcNow.AddMinutes(-1))).GenerateAccessToken(
            userKey.ToString(), "u@example.com", [SystemRoleRules.Member], kurinKey?.ToString(), hasSecondFactor: false);

    private static string MintedNow(Guid userKey) =>
        Jwt(TimeProvider.System).GenerateAccessToken(userKey.ToString(), "u@example.com", [SystemRoleRules.Member], null, hasSecondFactor: false);

    private static JwtService Jwt(TimeProvider clock) => new(Configuration(), clock);

    private static IConfiguration Configuration() =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = Key,
            ["Jwt:Issuer"] = Issuer,
            ["Jwt:Audience"] = Audience,
            ["Jwt:ExpiresInMinutes"] = "5"
        }).Build();

    private sealed class StoppedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    /// <summary>The bearer handler as Program.cs configures it, the middleware behind it, one endpoint.</summary>
    private sealed class StaleHost : IAsyncDisposable
    {
        private readonly WebApplication _app;
        private readonly HttpClient _client;

        private StaleHost(WebApplication app)
        {
            _app = app;
            _client = app.GetTestClient();
        }

        public IIdentityModule Signal => _app.Services.GetRequiredService<IIdentityModule>();

        public static async Task<StaleHost> StartAsync()
        {
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
            builder.WebHost.UseTestServer();
            builder.Configuration.AddConfiguration(Configuration());
            builder.Services.AddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IAccessChangeService, AccessChangeService>();
            builder.Services.AddScoped<IIdentityModule, ProjectK.BusinessLogic.Modules.IdentityModule.IdentityModule>();
            builder.Services.AddScoped(typeof(Lazy<>), typeof(ProjectK.BusinessLogic.Shared.Services.LazyService<>));

            builder.Services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options => options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = Issuer,
                    ValidAudience = Audience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = "sub"
                });

            var app = builder.Build();
            app.UseAuthentication();
            app.UseMiddleware<AccessStaleHeaderMiddleware>();
            app.MapGet("/api/probe", () => Results.Ok());
            await app.StartAsync();
            return new StaleHost(app);
        }

        public Task<HttpResponseMessage> GetAsync(string? token)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/probe");
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            return _client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            _client.Dispose();
            await _app.StopAsync();
            await _app.DisposeAsync();
        }
    }
}
