namespace ProjectK.Common.Dtos.IdentityModule;

public class JwtResponseDto
{
    public string AccessToken { get; set; } = null!;
    public RefreshTokenDto RefreshToken { get; set; } = null!;
}
