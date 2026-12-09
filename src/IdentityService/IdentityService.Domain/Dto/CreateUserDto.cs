namespace IdentityService.Domain.Dto;

public class CreateUserDto
{
    public string FullName {get; set;}
    public string Email {get; set;}
    public string Password {get; set;}
}