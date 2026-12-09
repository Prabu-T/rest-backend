using Shared.Common.Domain.Model;

namespace IdentityService.Application.IdentityModule.Contract.IRepository;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task AddAsync(User user);
    Task<bool> ExistsByEmailAsync(string email);
}