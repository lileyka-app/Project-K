using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ProjectK.API.Controllers.IdentityModule;
using ProjectK.API.Tests.TestHelpers;
using ProjectK.BusinessLogic.Modules.IdentityModule.Features.Mfa;
using ProjectK.Common.Dtos.IdentityModule;
using ProjectK.Common.Enums.Shared;
using ProjectK.Common.Models.Shared;

namespace ProjectK.API.Tests.Controllers;

public class MfaControllerTests
{
    private readonly Mock<IMediator> _mediatorMock;
    private readonly MfaController _controller;

    public MfaControllerTests()
    {
        _mediatorMock = new Mock<IMediator>();

        _controller = new MfaController(_mediatorMock.Object)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };
    }

    [Fact]
    public async Task GetMfaSetup_ShouldSendQueryForCurrentUser()
    {
        // Arrange
        var userKey = Guid.NewGuid();
        SetCurrentUser(userKey);
        var setup = new MfaSetupResponseDto("shared-key", "otpauth://totp/Project-K:user@example.com", "qr-base64");

        _mediatorMock.Setup(m => m.Send(It.IsAny<GetMfaSetupQuery>(), default))
            .ReturnsAsync(new ServiceResult<MfaSetupResponseDto>(ResultType.Success, setup));

        // Act
        var result = await _controller.GetMfaSetup();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(setup, okResult.Value);
        _mediatorMock.Verify(m => m.Send(
            It.Is<GetMfaSetupQuery>(q => q.UserKey == userKey),
            default), Times.Once);
    }

    [Fact]
    public async Task EnableMfa_ShouldSendCommandForCurrentUser()
    {
        // Arrange
        var userKey = Guid.NewGuid();
        SetCurrentUser(userKey);
        var request = new MfaVerifyRequest("123 456");
        var response = new MfaEnableResponseDto(true, new[] { "code-1", "code-2" });

        _mediatorMock.Setup(m => m.Send(It.IsAny<EnableMfaCommand>(), default))
            .ReturnsAsync(new ServiceResult<MfaEnableResponseDto>(ResultType.Success, response));

        // Act
        var result = await _controller.EnableMfa(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(response, okResult.Value);
        _mediatorMock.Verify(m => m.Send(
            It.Is<EnableMfaCommand>(cmd => cmd.UserKey == userKey && cmd.Code == request.Code),
            default), Times.Once);
    }

    [Fact]
    public async Task EnableMfa_ShouldSetTheRefreshCookie_ForTheSessionThatReplacesTheEndedOnes()
    {
        // Arrange
        SetCurrentUser(Guid.NewGuid());
        var tokens = new JwtResponseDto
        {
            AccessToken = "fresh-access",
            RefreshToken = new RefreshTokenDto { Token = "fresh-refresh", Expires = DateTime.UtcNow.AddDays(7) }
        };
        _mediatorMock.Setup(m => m.Send(It.IsAny<EnableMfaCommand>(), default))
            .ReturnsAsync(new ServiceResult<MfaEnableResponseDto>(ResultType.Success, new MfaEnableResponseDto(true, [], tokens)));

        // Act
        var result = await _controller.EnableMfa(new MfaVerifyRequest("123456"));

        // Assert
        Assert.IsType<OkObjectResult>(result);
        Assert.Contains("fresh-refresh", _controller.Response.Headers["Set-Cookie"].ToString());
    }

    [Fact]
    public async Task RotateMfaRecoveryCodes_ShouldSendCommandForCurrentUser()
    {
        // Arrange
        var userKey = Guid.NewGuid();
        SetCurrentUser(userKey);
        var request = new MfaRecoveryCodesRequest("current-password");
        var response = new MfaRecoveryCodesResponseDto(new[] { "code-1" });

        _mediatorMock.Setup(m => m.Send(It.IsAny<GenerateMfaRecoveryCodesCommand>(), default))
            .ReturnsAsync(new ServiceResult<MfaRecoveryCodesResponseDto>(ResultType.Success, response));

        // Act
        var result = await _controller.RotateMfaRecoveryCodes(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result);
        Assert.Equal(response, okResult.Value);
        _mediatorMock.Verify(m => m.Send(
            It.Is<GenerateMfaRecoveryCodesCommand>(cmd =>
                cmd.UserKey == userKey && cmd.CurrentPassword == request.CurrentPassword),
            default), Times.Once);
    }

    [Fact]
    public async Task VerifyMfaLogin_ShouldSetCookie_WhenVerificationReturnsTokens()
    {
        // Arrange
        var request = new MfaLoginRequest("user@example.com", "123456", true);
        var tokens = new JwtResponseDto
        {
            AccessToken = "AccessToken",
            RefreshToken = new RefreshTokenDto
            {
                Token = "MfaRefreshToken",
                Expires = DateTime.UtcNow.AddDays(7),
                Created = DateTime.UtcNow
            }
        };
        var response = Logins.Empty with { Email = request.Email, Tokens = tokens };

        _mediatorMock.Setup(m => m.Send(It.IsAny<VerifyMfaLoginCommand>(), default))
            .ReturnsAsync(new ServiceResult<LoginUserDto>(ResultType.Success, response));

        // Act
        var result = await _controller.VerifyMfaLogin(request);

        // Assert
        Assert.IsType<OkObjectResult>(result);
        Assert.Contains("refreshToken=MfaRefreshToken", _controller.Response.Headers["Set-Cookie"].ToString());
        _mediatorMock.Verify(m => m.Send(
            It.Is<VerifyMfaLoginCommand>(cmd =>
                cmd.Email == request.Email &&
                cmd.Code == request.Code &&
                cmd.RememberMe == request.RememberMe),
            default), Times.Once);
    }

    [Fact]
    public async Task VerifyMfaLogin_ShouldNotSetCookie_WhenMfaIsUnauthorized()
    {
        // Arrange
        var request = new MfaLoginRequest("user@example.com", "bad-code", false);

        _mediatorMock.Setup(m => m.Send(It.IsAny<VerifyMfaLoginCommand>(), default))
            .ReturnsAsync(new ServiceResult<LoginUserDto>(ResultType.Unauthorized));

        // Act
        var result = await _controller.VerifyMfaLogin(request);

        // Assert
        ApiErrorAssert.HasError(result, StatusCodes.Status401Unauthorized);
        Assert.DoesNotContain("refreshToken", _controller.Response.Headers["Set-Cookie"].ToString());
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
