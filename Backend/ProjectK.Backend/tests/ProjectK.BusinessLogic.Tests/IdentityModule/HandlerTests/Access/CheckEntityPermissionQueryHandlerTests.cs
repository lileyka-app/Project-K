using Moq;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Access;
using ProjectK.BusinessLogic.Modules.IdentityModule.Services;
using ProjectK.Common.Contracts.IdentityModule;
using ProjectK.Common.Enums.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.IdentityModule;

namespace ProjectK.BusinessLogic.Tests.IdentityModule.HandlerTests.Access;

public class CheckEntityPermissionQueryHandlerTests
{
    private readonly Mock<IResourcePermissionService> _resourceAccessServiceMock;
    private readonly CheckEntityPermissionQueryHandler _handler;

    public CheckEntityPermissionQueryHandlerTests()
    {
        _resourceAccessServiceMock = new Mock<IResourcePermissionService>();
        _handler = new CheckEntityPermissionQueryHandler(_resourceAccessServiceMock.Object);
    }

    [Fact]
    public async Task Handle_ShouldReturnTrue_WhenResourceAccessServiceAllows()
    {
        var memberKey = Guid.NewGuid();
        var query = new CheckEntityPermissionQuery
        {
            EntityType = "member",
            EntityKey = memberKey.ToString(),
            ActiveKurinKey = Guid.NewGuid().ToString() // should be ignored
        };

        _resourceAccessServiceMock
            .Setup(x => x.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PermissionDecisionModel.Allow());

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.True(result.Data);

        _resourceAccessServiceMock.Verify(x =>
            x.CheckAccessAsync(ResourceType.Member, ResourceAction.Read, memberKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_ShouldReturnFalse_WhenResourceAccessServiceDenies()
    {
        var groupKey = Guid.NewGuid();
        var query = new CheckEntityPermissionQuery
        {
            EntityType = "group",
            EntityKey = groupKey.ToString(),
            ActiveKurinKey = Guid.NewGuid().ToString() // should be ignored
        };

        _resourceAccessServiceMock
            .Setup(x => x.CheckAccessAsync(ResourceType.Group, ResourceAction.Read, groupKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PermissionDecisionModel.Deny("Different scope."));

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.False(result.Data);
    }

    [Fact]
    public async Task Handle_ShouldReturnBadRequest_WhenEntityTypeIsInvalid()
    {
        var entityKey = Guid.NewGuid();
        var query = new CheckEntityPermissionQuery
        {
            EntityType = "invalid",
            EntityKey = entityKey.ToString(),
            ActiveKurinKey = Guid.NewGuid().ToString()
        };

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.Equal(ResultType.BadRequest, result.Type);
        Assert.False(result.Data);

        _resourceAccessServiceMock.Verify(x =>
            x.CheckAccessAsync(It.IsAny<ResourceType>(), It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldReturnBadRequest_WhenEntityKeyIsInvalidGuid()
    {
        var query = new CheckEntityPermissionQuery
        {
            EntityType = "member",
            EntityKey = "not-a-guid",
            ActiveKurinKey = Guid.NewGuid().ToString()
        };

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.Equal(ResultType.BadRequest, result.Type);
        Assert.False(result.Data);

        _resourceAccessServiceMock.Verify(x =>
            x.CheckAccessAsync(It.IsAny<ResourceType>(), It.IsAny<ResourceAction>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_ShouldMapKurinAliasKv_ToKurinResourceType()
    {
        var kurinKey = Guid.NewGuid();
        var query = new CheckEntityPermissionQuery
        {
            EntityType = "kv",
            EntityKey = kurinKey.ToString(),
            ActiveKurinKey = Guid.NewGuid().ToString()
        };

        _resourceAccessServiceMock
            .Setup(x => x.CheckAccessAsync(ResourceType.Kurin, ResourceAction.Read, kurinKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PermissionDecisionModel.Allow());

        var result = await _handler.Handle(query, CancellationToken.None);

        Assert.Equal(ResultType.Success, result.Type);
        Assert.True(result.Data);

        _resourceAccessServiceMock.Verify(x =>
            x.CheckAccessAsync(ResourceType.Kurin, ResourceAction.Read, kurinKey, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public void Constructor_ShouldInitializeResourceAccessServiceCorrectly()
    {
        var handler = new CheckEntityPermissionQueryHandler(_resourceAccessServiceMock.Object);
        Assert.NotNull(handler);
    }
}
