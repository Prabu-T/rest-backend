namespace IdentityService.Domain.Dto;

public class AccessTokenDto
{
    public required string AccessToken {get; set;}
    public DateTime AccessTokenExpiresAtUtc {get; set;}

    public required string RefreshToken {get; set;}
    public DateTime RefreshTokenExpiresAtUtc {get; set;}

    public Guid UserId {get; set;}
    public required string Email {get; set;}
    public required string FullName {get; set;}
}