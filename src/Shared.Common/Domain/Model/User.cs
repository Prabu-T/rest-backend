namespace Shared.Common.Domain.Model;

public class User: BaseModel
{
    public Guid Id {get; set;}
    public string Email {get; set;} = default!;
    public string PasswordHash { get; set; } = default!;
    public string FistName { get; set; } = default!;
    public string LastName { get; set; } = default!;
}