
namespace IdentityService.Application.IdentityModule.Contract.IService;

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string passwordHash, string password);
}