namespace Shared.Common.Domain.Model;

public class User
{
    public Guid Id {get; set;}
    public string Email {get; set;} = default!;
    public string PasswordHash { get; set; } = default!;
    public string FullName { get; set; } = default!;
    public DateTime CreatedAtUtc {get; set;}
}