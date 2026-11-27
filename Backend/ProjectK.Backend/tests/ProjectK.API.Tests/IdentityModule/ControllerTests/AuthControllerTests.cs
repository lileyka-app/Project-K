using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProjectK.API.Controllers.IdentityModule;
using ProjectK.API.Tests.TestHelpers;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Access;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Onboarding;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Session;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.API.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();

        _controller = new AuthController(_mediatorMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    [Fact]
    public async Task RegisterKurin_ShouldAnswerCreated_WithTheInvitation()
    {
        // The route takes no password any more: the founder chooses one on activation.
        var command = new InviteKurinFounderCommand("founder@example.com", "Kurin", "Founder", null, 1, null);
        var invitation = new KurinFounderAccountInvitationDto(Guid.NewGuid(), Guid.NewGuid(), command.Email, InvitationSent: true);
        _mediatorMock.Setup(m => m.Send(command, default))
            .ReturnsAsync(new ServiceResult<KurinFounderAccountInvitationDto>(ResultType.Created, invitation));

        var result = await _controller.RegisterKurin(command);

        var created = Assert.IsType<CreatedResult>(result);
        Assert.Equal(invitation, created.Value);
    }

    [Fact]
    public async Task Login_ShouldSetCookie_WhenLoginSuccessful()
    {
        // Arrange
        var request = new LoginUserRequest { Email = "test@test.com", Password = "pass" };

        var tokens = new JwtResponseDto
        {
            AccessToken = "AccessToken",
            RefreshToken = new RefreshTokenDto
            {
                Token = "RefreshToken",
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow,
            }
        };

        var serviceResult = new ServiceResult<LoginUserDto>(ResultType.Success, Logins.Empty with { Tokens = tokens });

        _mediatorMock.Setup(m => m.Send(It.IsAny<LoginUserCommand>(), default))
            .ReturnsAsync(serviceResult);

        // Act
        var result = await _controller.Login(request);

        // Assert
        Assert.IsType<OkObjectResult>(result);
        _mediatorMock.Verify(m => m.Send(
            It.Is<LoginUserCommand>(c => c.Email == request.Email && c.Password == request.Password && c.MfaTrustToken == null),
            default));
        var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("refreshToken", setCookieHeader);
        Assert.Contains("samesite=lax", setCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secure", setCookieHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_ShouldSetSecureSameSiteNoneCookie_WhenRequestIsHttps()
    {
        // Arrange
        _controller.Request.Scheme = "https";
        var request = new LoginUserRequest { Email = "test@test.com", Password = "pass" };
        var tokens = new JwtResponseDto
        {
            AccessToken = "AccessToken",
            RefreshToken = new RefreshTokenDto
            {
                Token = "RefreshToken",
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow,
            }
        };

        _mediatorMock.Setup(m => m.Send(It.IsAny<LoginUserCommand>(), default))
            .ReturnsAsync(new ServiceResult<LoginUserDto>(ResultType.Success, Logins.Empty with { Tokens = tokens }));

        // Act
        var result = await _controller.Login(request);

        // Assert
        Assert.IsType<OkObjectResult>(result);
        var setCookieHeader = _controller.Response.Headers["Set-Cookie"].ToString();
        Assert.Contains("refreshToken", setCookieHeader);
        Assert.Contains("samesite=none", setCookieHeader, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", setCookieHeader, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_ShouldReturnUnauthorized_WhenLoginFails()
    {
        // Arrange
        var request = new LoginUserRequest { Email = "bad@test.com", Password = "wrong" };
        var serviceResult = new ServiceResult<LoginUserDto>(ResultType.Unauthorized);

        _mediatorMock.Setup(m => m.Send(It.IsAny<LoginUserCommand>(), default))
            .ReturnsAsync(serviceResult);

        // Act
        var result = await _controller.Login(request);

        // Assert
        ApiErrorAssert.HasError(result, StatusCodes.Status401Unauthorized);
    }

    [Fact]
    public async Task Refresh_ShouldReturnUnauthorized_WhenNoCookie()
    {
        // Arrange
        // no refreshToken cookie set

        // Act
        var result = await _controller.Refresh();

        // Assert
        // Every failure now carries { error, message }; assert the contract, not the result type.
        var unauthorized = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthorized.StatusCode);
    }

    [Fact]
    public async Task Refresh_ShouldDeleteCookieWithoutLogout_WhenRefreshTokenIsInvalid()
    {
        // Arrange
        _controller.Request.Headers.Cookie = "refreshToken=invalid-token";
        _mediatorMock.Setup(m => m.Send(It.IsAny<RefreshTokenCommand>(), default))
            .ReturnsAsync(new ServiceResult<RefreshTokenResponseDto>(ResultType.Unauthorized));

        // Act
        var result = await _controller.Refresh();

        // Assert
        // Every failure now carries { error, message }; assert the contract, not the result type.
        var unauthorized = Assert.IsType<ObjectResult>(result);
        Assert.Equal(StatusCodes.Status401Unauthorized, unauthorized.StatusCode);
        Assert.Contains("refreshToken=", _controller.Response.Headers["Set-Cookie"].ToString());
        _mediatorMock.Verify(m => m.Send(It.IsAny<LogoutUserCommand>(), default), Times.Never);
    }

    [Fact]
    public async Task Refresh_ShouldUseValidToken_WhenDuplicateRefreshTokenCookiesExist()
    {
        // Arrange
        _controller.Request.Headers.Cookie = "refreshToken=stale-token; refreshToken=valid-token";
        var refreshedJwt = new RefreshTokenResponseDto
        {
            AccessToken = "new-access-token",
            RefreshToken = new RefreshTokenDto
            {
                Token = "new-refresh-token",
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow
            }
        };

        _mediatorMock.Setup(m => m.Send(
                It.Is<RefreshTokenCommand>(c => c.RefreshToken == "stale-token"),
                default))
            .ReturnsAsync(new ServiceResult<RefreshTokenResponseDto>(ResultType.Unauthorized));
        _mediatorMock.Setup(m => m.Send(
                It.Is<RefreshTokenCommand>(c => c.RefreshToken == "valid-token"),
                default))
            .ReturnsAsync(new ServiceResult<RefreshTokenResponseDto>(ResultType.Success, refreshedJwt));

        // Act
        var result = await _controller.Refresh();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(refreshedJwt, okResult.Value);
        Assert.Contains("new-refresh-token", _controller.Response.Headers["Set-Cookie"].ToString());
        _mediatorMock.Verify(m => m.Send(It.Is<RefreshTokenCommand>(c => c.RefreshToken == "stale-token"), default), Times.Once);
        _mediatorMock.Verify(m => m.Send(It.Is<RefreshTokenCommand>(c => c.RefreshToken == "valid-token"), default), Times.Once);
    }

    [Fact]
    public async Task CheckAccess_ShouldReturnOk_WhenMediatorReturnsTrue()
    {
        // Arrange
        var request = new CheckEntityPermissionRequest
        {
            EntityType = "TestEntity",
            EntityKey = "123",
            ActiveKurinKey = Guid.NewGuid().ToString()
        };

        var serviceResult = new ServiceResult<bool>(ResultType.Success, true);

        _mediatorMock.Setup(m => m.Send(It.IsAny<CheckEntityPermissionQuery>(), default))
            .ReturnsAsync(serviceResult);

        // Act
        var result = await _controller.CheckAccess(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        var boolValue = (bool)okResult.Value!;
        Assert.True(boolValue);

        _mediatorMock.Verify(m => m.Send(
            It.Is<CheckEntityPermissionQuery>(q =>
                q.EntityType == request.EntityType
                && q.EntityKey == request.EntityKey
                && q.ActiveKurinKey == null),
            default), Times.Once);
    }

    private void SetCurrentUser(Guid userKey)
    {
        var claims = new[] { new Claim(ClaimTypes.NameIdentifier, userKey.ToString()) };
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity(claims))
            }
        };
    }

}
