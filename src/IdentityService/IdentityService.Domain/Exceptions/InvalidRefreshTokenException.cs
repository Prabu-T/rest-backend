namespace IdentityService.Domain.Exceptions;

public class InvalidRefreshTokenException : Exception
{
    public InvalidRefreshTokenException(): base("The refresh token is missing, expired, or has already been used."){}
}